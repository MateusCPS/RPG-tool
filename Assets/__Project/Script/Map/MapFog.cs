using System;
using UnityEngine;

public class MapFog : MonoBehaviour
{
    [SerializeField] MapBoard map;
    [SerializeField] int maxCells = 128;
    [SerializeField] bool logChanges;

    byte[] pendingPacked;
    bool strokeChanged;

    public FogMode DefaultMode { get; private set; } = FogMode.Open;
    public FogGrid Grid { get; private set; }
    public FogPaint[] Painted { get; private set; }
    public FogMode[] Modes { get; private set; }
    public int PackedLength => Grid == null ? 0 : FogPaintPacking.PackedLength(Grid.Count);

    public event Action Changed;
    public event Action Committed;

    void OnEnable()
    {
        map.MapChanged += OnMapChanged;
        Resize();
        Resolve();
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
            DefaultMode = FogMode.Open;
            ClearPainted();
            pendingPacked = null;
        }
        else if (pendingPacked != null)
        {
            TryApplyPacked(pendingPacked);
        }

        Resolve();
        if (loadedHere) Commit();
    }

    public void SetDefaultMode(FogMode mode)
    {
        if (DefaultMode == mode) return;
        DefaultMode = mode;
        Resolve();
        Commit();
    }

    public void PaintStroke(Vector3 from, Vector3 to, float radiusMeters, FogPaint paint)
    {
        if (Grid == null || !TryGetSpace(out MapSpace space)) return;

        bool changed = FogRules.PaintStroke(Grid,
            space.ToPixelX(from.x), space.ToPixelY(from.z),
            space.ToPixelX(to.x), space.ToPixelY(to.z),
            space.ToPixels(radiusMeters), paint, Painted);
        if (!changed) return;

        strokeChanged = true;
        Resolve();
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
        Resolve();
        Commit();
    }

    public bool PackPainted(byte[] packed)
    {
        if (Painted == null || packed.Length != PackedLength) return false;
        FogPaintPacking.Pack(Painted, packed);
        return true;
    }

    public void ApplyRemote(FogMode defaultMode, byte[] packed)
    {
        DefaultMode = defaultMode;
        pendingPacked = TryApplyPacked(packed) ? null : packed;
        Resolve();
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
            Modes = null;
            return;
        }
        if (Grid != null && Grid.ImageWidth == size.x && Grid.ImageHeight == size.y) return;

        Grid = new FogGrid(size.x, size.y, maxCells);
        Painted = new FogPaint[Grid.Count];
        Modes = new FogMode[Grid.Count];
    }

    void ClearPainted()
    {
        if (Painted != null) Array.Clear(Painted, 0, Painted.Length);
    }

    void Resolve()
    {
        if (Grid != null) FogRules.Resolve(Painted, DefaultMode, Modes);
        Changed?.Invoke();
    }

    void Commit()
    {
        if (logChanges) LogState();
        Committed?.Invoke();
    }

    void LogState()
    {
        if (Modes == null)
        {
            Debug.Log("Névoa: sem mapa.");
            return;
        }

        int open = 0, outline = 0, hidden = 0;
        foreach (FogMode mode in Modes)
        {
            if (mode == FogMode.Open) open++;
            else if (mode == FogMode.Outline) outline++;
            else hidden++;
        }
        Debug.Log($"Névoa: padrão {DefaultMode}; células: {open} abertas, {outline} contorno, {hidden} ocultas.");
    }
}
