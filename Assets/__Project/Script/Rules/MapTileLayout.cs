using System;
using System.Collections.Generic;

public class MapTileLayout
{
    public MapTileLayout(int imageWidth, int imageHeight, int tileSize)
    {
        if (imageWidth <= 0) throw new ArgumentOutOfRangeException(nameof(imageWidth));
        if (imageHeight <= 0) throw new ArgumentOutOfRangeException(nameof(imageHeight));
        if (tileSize <= 0) throw new ArgumentOutOfRangeException(nameof(tileSize));

        ImageWidth = imageWidth;
        ImageHeight = imageHeight;
        TileSize = tileSize;
        Columns = (imageWidth + tileSize - 1) / tileSize;
        Rows = (imageHeight + tileSize - 1) / tileSize;
    }

    public int ImageWidth { get; }
    public int ImageHeight { get; }
    public int TileSize { get; }
    public int Columns { get; }
    public int Rows { get; }
    public int Count => Columns * Rows;

    public int IndexOf(int column, int row) => row * Columns + column;

    public void GetRect(int index, out int x, out int y, out int width, out int height)
    {
        if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));

        int column = index % Columns;
        int row = index / Columns;
        x = column * TileSize;
        y = row * TileSize;
        width = Math.Min(TileSize, ImageWidth - x);
        height = Math.Min(TileSize, ImageHeight - y);
    }

    public int CollectVisible(float minX, float minY, float maxX, float maxY, int marginTiles, List<int> results)
    {
        results.Clear();
        if (maxX <= minX || maxY <= minY) return 0;
        if (maxX <= 0f || maxY <= 0f || minX >= ImageWidth || minY >= ImageHeight) return 0;

        int firstColumn = Clamp(FirstIndex(minX) - marginTiles, Columns);
        int lastColumn = Clamp(LastIndex(maxX) + marginTiles, Columns);
        int firstRow = Clamp(FirstIndex(minY) - marginTiles, Rows);
        int lastRow = Clamp(LastIndex(maxY) + marginTiles, Rows);

        for (int row = firstRow; row <= lastRow; row++)
            for (int column = firstColumn; column <= lastColumn; column++)
                results.Add(IndexOf(column, row));

        return results.Count;
    }

    public static bool ShouldUseTiles(float screenPixelsPerImagePixel, float minScreenPixels) =>
        screenPixelsPerImagePixel >= minScreenPixels;

    int FirstIndex(float pixels) => (int)Math.Floor(pixels / TileSize);

    int LastIndex(float pixels) => (int)Math.Ceiling(pixels / TileSize) - 1;

    static int Clamp(int value, int count) => value < 0 ? 0 : value >= count ? count - 1 : value;
}
