using System;

public class FogGrid
{
    public FogGrid(int imageWidth, int imageHeight, int maxCells)
    {
        if (imageWidth <= 0) throw new ArgumentOutOfRangeException(nameof(imageWidth));
        if (imageHeight <= 0) throw new ArgumentOutOfRangeException(nameof(imageHeight));
        if (maxCells <= 0) throw new ArgumentOutOfRangeException(nameof(maxCells));

        ImageWidth = imageWidth;
        ImageHeight = imageHeight;
        CellSize = (Math.Max(imageWidth, imageHeight) + maxCells - 1) / maxCells;
        Columns = (imageWidth + CellSize - 1) / CellSize;
        Rows = (imageHeight + CellSize - 1) / CellSize;
    }

    public int ImageWidth { get; }
    public int ImageHeight { get; }
    public int CellSize { get; }
    public int Columns { get; }
    public int Rows { get; }
    public int Count => Columns * Rows;

    public int IndexOf(int column, int row) => row * Columns + column;

    public void GetCenter(int index, out float x, out float y)
    {
        if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));

        x = (index % Columns + 0.5f) * CellSize;
        y = (index / Columns + 0.5f) * CellSize;
    }

    public int CellAt(float x, float y) => IndexOf(ColumnAt(x), RowAt(y));

    public int ColumnAt(float x) => Clamp((int)Math.Floor(x / CellSize), Columns);

    public int RowAt(float y) => Clamp((int)Math.Floor(y / CellSize), Rows);

    static int Clamp(int value, int count) => value < 0 ? 0 : value >= count ? count - 1 : value;
}
