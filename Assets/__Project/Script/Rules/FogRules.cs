using System;

public static class FogRules
{
    public static void Resolve(FogPaint[] painted, FogMode defaultMode, FogMode[] modes)
    {
        if (painted.Length != modes.Length) throw new ArgumentException("Pintura e modos com tamanhos diferentes.");

        for (int i = 0; i < modes.Length; i++)
            modes[i] = painted[i] == FogPaint.Default ? defaultMode : (FogMode)((byte)painted[i] - 1);
    }

    public static bool PaintStroke(FogGrid grid, float x0, float y0, float x1, float y1, float radius, FogPaint paint, FogPaint[] painted)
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

    public static void AddVision(FogGrid grid, float centerX, float centerY, float radius, bool[] visible)
    {
        CheckLength(grid, visible.Length);
        if (radius <= 0f) return;

        int firstColumn = grid.ColumnAt(centerX - radius);
        int lastColumn = grid.ColumnAt(centerX + radius);
        int firstRow = grid.RowAt(centerY - radius);
        int lastRow = grid.RowAt(centerY + radius);
        float radiusSquared = radius * radius;

        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                int cell = grid.IndexOf(column, row);
                grid.GetCenter(cell, out float x, out float y);
                float dx = x - centerX;
                float dy = y - centerY;
                if (dx * dx + dy * dy <= radiusSquared) visible[cell] = true;
            }
        }
    }

    public static bool MarkExplored(FogMode[] modes, bool[] visible, bool[] explored)
    {
        bool changed = false;
        for (int i = 0; i < explored.Length; i++)
        {
            if (explored[i] || !visible[i] || modes[i] == FogMode.Open) continue;
            explored[i] = true;
            changed = true;
        }
        return changed;
    }

    public static bool IsSharp(FogMode mode, bool visible) => mode == FogMode.Open || visible;

    public static bool CanSeeToken(bool hidden, bool isOwner, FogMode cellMode, bool cellVisible) =>
        !hidden && (isOwner || IsSharp(cellMode, cellVisible));

    public static bool CanLoadTile(FogGrid grid, int x, int y, int width, int height, FogMode[] modes, bool[] visible, bool[] explored)
    {
        if (width <= 0 || height <= 0) return false;

        int firstColumn = grid.ColumnAt(x);
        int lastColumn = grid.ColumnAt(x + width - 1);
        int firstRow = grid.RowAt(y);
        int lastRow = grid.RowAt(y + height - 1);

        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                int cell = grid.IndexOf(column, row);
                if (modes[cell] == FogMode.Open || visible[cell] || explored[cell]) return true;
            }
        }
        return false;
    }

    static void CheckLength(FogGrid grid, int length)
    {
        if (length != grid.Count) throw new ArgumentException($"Esperava {grid.Count} células, veio {length}.");
    }
}
