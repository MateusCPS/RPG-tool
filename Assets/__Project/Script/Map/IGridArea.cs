using UnityEngine;

public interface IGridArea
{
    Vector2 Min { get; }
    Vector2 Max { get; }
    float CellSize { get; }
}
