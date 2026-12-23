using System;

public static class FogRules
{
    public static bool PaintStroke(FogGrid grid, float x0, float y0, float x1, float y1, float radius, CellPaint paint, CellPaint[] painted)
    {
        CheckLength(grid, painted.Length);
        if (radius <= 0f) return false;

        int firstColumn = grid.ColumnAt(Math.Min(x0, x1) - radius);
        int lastColumn = grid.ColumnAt(Math.Max(x0, x1) + radius);
        int firstRow = grid.RowAt(Math.Min(y0, y1) - radius);
        int lastRow = grid.RowAt(Math.Max(y0, y1) + radius);

        float dx = x1 - x0;
        float dy = y1 - y0;
        float lengthSquared = dx * dx + dy * dy;
        float radiusSquared = radius * radius;
        bool changed = false;

        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                int cell = grid.IndexOf(column, row);
                if (painted[cell] == paint) continue;

                grid.GetCenter(cell, out float x, out float y);
                float t = lengthSquared > 0f ? ((x - x0) * dx + (y - y0) * dy) / lengthSquared : 0f;
                t = t < 0f ? 0f : t > 1f ? 1f : t;
                float ex = x - (x0 + t * dx);
                float ey = y - (y0 + t * dy);
                if (ex * ex + ey * ey > radiusSquared) continue;

                painted[cell] = paint;
                changed = true;
            }
        }
        return changed;
    }

    static void CheckLength(FogGrid grid, int length)
    {
        if (length != grid.Count) throw new ArgumentException($"Esperava {grid.Count} células, veio {length}.");
    }
}
