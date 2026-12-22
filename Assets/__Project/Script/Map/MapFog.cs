using System;
using UnityEngine;

public class MapFog : MonoBehaviour
{
    [SerializeField] MapBoard map;
    [SerializeField] int maxCells = 128;
    [SerializeField] bool logChanges;

    [Header("Visão padrão dos tokens")]
    [SerializeField] float defaultNear = 3f;
    [SerializeField] float defaultAngle = 120f;
    [SerializeField] float defaultRange = 18f;

    byte[] pendingPacked;
    bool strokeChanged;

    public TimeOfDay TimeOfDay { get; private set; } = TimeOfDay.Day;
    public FogGrid Grid { get; private set; }
    public CellPaint[] Painted { get; private set; }
    public int PackedLength => Grid == null ? 0 : FogPaintPacking.PackedLength(Grid.Count);
    public TokenVision DefaultVision => new TokenVision(defaultNear, defaultAngle, defaultRange);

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
        Commit();
    }

    public void ClearPaint()
    {
        if (Painted == null) return;
        ClearPainted();
        NotifyChanged();
        Commit();
    }

    public byte[] CaptureWalls()
    {
        if (Painted == null) return null;

        bool any = false;
        foreach (CellPaint paint in Painted)
        {
            if (paint == CellPaint.None) continue;
            any = true;
            break;
        }
        if (!any) return null;

        var packed = new byte[PackedLength];
        return PackPainted(packed) ? packed : null;
    }

    public void LoadWalls(byte[] packed)
    {
        if (Painted == null) return;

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
