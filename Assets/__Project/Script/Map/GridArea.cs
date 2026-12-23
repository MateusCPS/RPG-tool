using UnityEngine;

public class GridArea : IGridArea
{
    public GridArea(IGridArea source)
    {
        Min = source.Min;
        Max = source.Max;
        CellSize = source.CellSize;
    }

    public Vector2 Min { get; }
    public Vector2 Max { get; }
    public float CellSize { get; }
}
