using System;
using System.Collections.Generic;
using UnityEngine;

public class MapFog : MonoBehaviour
{
    [SerializeField] MapBoard map;
    [SerializeField] int maxCells = 128;
    [SerializeField] bool logChanges;
    [SerializeField] int undoSteps = 20;

    [Header("Visão padrão dos tokens")]
    [SerializeField] float defaultNear = 3f;
    [SerializeField] float defaultAngle = 120f;
    [SerializeField] float defaultRange = 18f;

    byte[] pendingPacked;
    bool strokeChanged;
    byte[] strokeBefore;
    readonly List<byte[]> undo = new List<byte[]>();
    float[] shapeXs = new float[64];
    float[] shapeYs = new float[64];

    public TimeOfDay TimeOfDay { get; private set; } = TimeOfDay.Day;
    public FogGrid Grid { get; private set; }
    public CellPaint[] Painted { get; private set; }
    public int PackedLength => Grid == null ? 0 : FogPaintPacking.PackedLength(Grid.Count);
    public TokenVision DefaultVision => new TokenVision(defaultNear, defaultAngle, defaultRange);
    public bool CanUndo => undo.Count > 0;

    public TokenVision VisionOf(TokenData data) =>
        TokenVision.Resolve(data.visionNear, data.visionAngle, data.visionRange, DefaultVision);

    public bool Sees(TokenData viewer, float x, float z)
    {
        TokenVision vision = VisionOf(viewer);
        if (Grid == null || !TryGetSpace(out MapSpace space))
            return new VisionShape(viewer.x, viewer.z, viewer.facing, vision.Near, vision.Angle, vision.Range).Contains(x, z);

        VisionShape shape = ShapeInPixels(viewer, vision, space);
        float px = space.ToPixelX(x);
        float py = space.ToPixelY(z);
        return shape.Contains(px, py) && VisionRules.ClearLine(Grid, Painted, shape.X, shape.Y, px, py);
    }

    public void MarkSeen(TokenData viewer, byte[] mask)
    {
        if (Grid == null || mask == null || mask.Length != Grid.Count || !TryGetSpace(out MapSpace space)) return;
        VisionRules.MarkVisible(Grid, Painted, ShapeInPixels(viewer, VisionOf(viewer), space), mask);
    }

    static VisionShape ShapeInPixels(TokenData viewer, TokenVision vision, MapSpace space) =>
        new VisionShape(space.ToPixelX(viewer.x), space.ToPixelY(viewer.z), viewer.facing,
            space.ToPixels(vision.Near), vision.Angle, space.ToPixels(vision.Range));

    public event Action Changed;
    public event Action Committed;

    void OnEnable()
    {
        map.MapChanged += OnMapChanged;
        Resize();
        NotifyChanged();
    }

    void OnDisable()
    {
        map.MapChanged -= OnMapChanged;
    }

    void OnMapChanged()
    {
        bool loadedHere = map.ImageBytes != null;
        Resize();
        if (loadedHere)
        {
            ClearPainted();
            pendingPacked = null;
            undo.Clear();
        }
        else if (pendingPacked != null)
        {
            TryApplyPacked(pendingPacked);
        }

        NotifyChanged();
        if (loadedHere) Commit();
    }

    public void SetTimeOfDay(TimeOfDay time)
    {
        if (TimeOfDay == time) return;
        TimeOfDay = time;
        NotifyChanged();
        Commit();
    }

    public void BeginStroke() => strokeBefore = Snapshot();

    public void PaintStroke(Vector3 from, Vector3 to, float radiusMeters, CellPaint paint)
    {
        if (Grid == null || !TryGetSpace(out MapSpace space)) return;

        bool changed = FogRules.PaintStroke(Grid,
            space.ToPixelX(from.x), space.ToPixelY(from.z),
            space.ToPixelX(to.x), space.ToPixelY(to.z),
            space.ToPixels(radiusMeters), paint, Painted);
        if (!changed) return;

        strokeChanged = true;
        NotifyChanged();
    }

    public void EndStroke()
    {
        if (!strokeChanged) return;
        strokeChanged = false;
        Remember(strokeBefore);
        strokeBefore = null;
        Commit();
    }

    public void ClearPaint()
    {
        if (Painted == null || !HasWalls()) return;
        Remember(Snapshot());
        ClearPainted();
        NotifyChanged();
        Commit();
    }

    public void PaintRectangle(Vector3 a, Vector3 b, bool filled, float widthMeters, CellPaint paint)
    {
        if (!TryGetEditSpace(out MapSpace space)) return;

        byte[] before = Snapshot();
        float x0 = space.ToPixelX(a.x);
        float y0 = space.ToPixelY(a.z);
        float x1 = space.ToPixelX(b.x);
        float y1 = space.ToPixelY(b.z);
        bool changed = filled
            ? WallShapes.FillRectangle(Grid, x0, y0, x1, y1, paint, Painted)
            : WallShapes.RectangleOutline(Grid, x0, y0, x1, y1, space.ToPixels(widthMeters * 0.5f), paint, Painted);
        FinishEdit(changed, before);
    }

    public void PaintCircle(Vector3 center, float radiusMeters, bool filled, float widthMeters, CellPaint paint)
    {
        if (radiusMeters <= 0f || !TryGetEditSpace(out MapSpace space)) return;

        byte[] before = Snapshot();
        float x = space.ToPixelX(center.x);
        float y = space.ToPixelY(center.z);
        float radius = space.ToPixels(radiusMeters);
        bool changed = filled
            ? WallShapes.FillCircle(Grid, x, y, radius, paint, Painted)
            : WallShapes.CircleOutline(Grid, x, y, radius, space.ToPixels(widthMeters * 0.5f), paint, Painted);
        FinishEdit(changed, before);
    }

    public void PaintPath(Vector3[] points, int count, bool closed, bool filled, float widthMeters, CellPaint paint)
    {
        if (count < 1 || !TryGetEditSpace(out MapSpace space)) return;

        if (shapeXs.Length < count)
        {
            shapeXs = new float[count];
            shapeYs = new float[count];
        }
        for (int i = 0; i < count; i++)
        {
            shapeXs[i] = space.ToPixelX(points[i].x);
            shapeYs[i] = space.ToPixelY(points[i].z);
        }

        byte[] before = Snapshot();
        bool changed = filled && closed
            ? WallShapes.FillPolygon(Grid, shapeXs, shapeYs, count, paint, Painted)
            : WallShapes.Path(Grid, shapeXs, shapeYs, count, closed, space.ToPixels(widthMeters * 0.5f), paint, Painted);
        FinishEdit(changed, before);
    }

    public bool UndoEdit()
    {
        if (Painted == null || undo.Count == 0) return false;

        byte[] previous = undo[undo.Count - 1];
        undo.RemoveAt(undo.Count - 1);
        if (previous.Length != PackedLength)
        {
            undo.Clear();
            return false;
        }

        FogPaintPacking.Unpack(previous, Painted);
        NotifyChanged();
        Commit();
        return true;
    }

    bool TryGetEditSpace(out MapSpace space)
    {
        space = default;
        return Grid != null && Painted != null && TryGetSpace(out space);
    }

    void FinishEdit(bool changed, byte[] before)
    {
        if (!changed) return;
        Remember(before);
        NotifyChanged();
        Commit();
    }

    byte[] Snapshot()
    {
        if (Painted == null) return null;
        var packed = new byte[PackedLength];
        FogPaintPacking.Pack(Painted, packed);
        return packed;
    }

    void Remember(byte[] snapshot)
    {
        if (snapshot == null) return;
        undo.Add(snapshot);
        if (undo.Count > undoSteps) undo.RemoveAt(0);
    }

    bool HasWalls()
    {
        foreach (CellPaint paint in Painted)
            if (paint != CellPaint.None) return true;
        return false;
    }

    public byte[] CaptureWalls()
    {
        if (Painted == null || !HasWalls()) return null;

        var packed = new byte[PackedLength];
        return PackPainted(packed) ? packed : null;
    }

    public void LoadWalls(byte[] packed)
    {
        if (Painted == null) return;
        undo.Clear();

        if (packed != null && packed.Length == PackedLength) FogPaintPacking.Unpack(packed, Painted);
        else
        {
            if (packed != null && packed.Length > 0) Debug.LogWarning("As paredes salvas não combinam com o tamanho deste mapa; ficaram de fora.");
            ClearPainted();
        }

        NotifyChanged();
        Commit();
    }

    public bool PackPainted(byte[] packed)
    {
        if (Painted == null || packed.Length != PackedLength) return false;
        FogPaintPacking.Pack(Painted, packed);
        return true;
    }

    public void ApplyRemote(TimeOfDay time, byte[] packed)
    {
        TimeOfDay = time;
        pendingPacked = TryApplyPacked(packed) ? null : packed;
        NotifyChanged();
        if (logChanges) LogState();
    }

    public bool TryGetSpace(out MapSpace space)
    {
        Vector2Int size = map.PixelSize;
        space = new MapSpace(size.x, size.y, map.PixelsPerCell, map.CellSize);
        return size.x > 0 && size.y > 0;
    }

    bool TryApplyPacked(byte[] packed)
    {
        if (Grid == null) return false;
        if (packed == null || packed.Length == 0)
        {
            ClearPainted();
            return true;
        }
        if (packed.Length != PackedLength) return false;

        FogPaintPacking.Unpack(packed, Painted);
        return true;
    }

    void Resize()
    {
        Vector2Int size = map.PixelSize;
        if (size.x <= 0 || size.y <= 0)
        {
            Grid = null;
            Painted = null;
            return;
        }
        if (Grid != null && Grid.ImageWidth == size.x && Grid.ImageHeight == size.y) return;

        Grid = new FogGrid(size.x, size.y, maxCells);
        Painted = new CellPaint[Grid.Count];
    }

    void ClearPainted()
    {
        if (Painted != null) Array.Clear(Painted, 0, Painted.Length);
    }

    void NotifyChanged() => Changed?.Invoke();

    void Commit()
    {
        if (logChanges) LogState();
        Committed?.Invoke();
    }

    void LogState()
    {
        string time = TimeOfDay == TimeOfDay.Day ? "Dia" : "Noite";
        if (Painted == null)
        {
            Debug.Log($"Visão: hora {time}; sem mapa.");
            return;
        }

        int walls = 0;
        foreach (CellPaint paint in Painted)
            if (paint == CellPaint.Wall) walls++;
        Debug.Log($"Visão: hora {time}; {walls} células de parede.");
    }
}
