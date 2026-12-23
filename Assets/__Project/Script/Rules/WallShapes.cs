using System;

public static class WallShapes
{
    public static float MinHalfWidth(FogGrid grid) => grid.CellSize * 0.7072f;

    public static bool FillRectangle(FogGrid grid, float x0, float y0, float x1, float y1, CellPaint paint, CellPaint[] painted)
    {
        CheckLength(grid, painted);
        float minX = Math.Min(x0, x1);
        float maxX = Math.Max(x0, x1);
        float minY = Math.Min(y0, y1);
        float maxY = Math.Max(y0, y1);

        bool changed = false;
        for (int row = grid.RowAt(minY); row <= grid.RowAt(maxY); row++)
        {
            for (int column = grid.ColumnAt(minX); column <= grid.ColumnAt(maxX); column++)
            {
                int cell = grid.IndexOf(column, row);
                grid.GetCenter(cell, out float x, out float y);
                if (x < minX || x > maxX || y < minY || y > maxY) continue;
                changed |= Set(painted, cell, paint);
            }
        }
        return changed;
    }

    public static bool RectangleOutline(FogGrid grid, float x0, float y0, float x1, float y1, float halfWidth, CellPaint paint, CellPaint[] painted)
    {
        CheckLength(grid, painted);
        float radius = Math.Max(halfWidth, MinHalfWidth(grid));
        bool changed = FogRules.PaintStroke(grid, x0, y0, x1, y0, radius, paint, painted);
        changed |= FogRules.PaintStroke(grid, x1, y0, x1, y1, radius, paint, painted);
        changed |= FogRules.PaintStroke(grid, x1, y1, x0, y1, radius, paint, painted);
        changed |= FogRules.PaintStroke(grid, x0, y1, x0, y0, radius, paint, painted);
        return changed;
    }

    public static bool FillCircle(FogGrid grid, float centerX, float centerY, float radius, CellPaint paint, CellPaint[] painted) =>
        Ring(grid, centerX, centerY, 0f, radius, paint, painted);

    public static bool CircleOutline(FogGrid grid, float centerX, float centerY, float radius, float halfWidth, CellPaint paint, CellPaint[] painted)
    {
        float width = Math.Max(halfWidth, MinHalfWidth(grid));
        return Ring(grid, centerX, centerY, radius - width, radius + width, paint, painted);
    }

    public static bool FillPolygon(FogGrid grid, float[] xs, float[] ys, int count, CellPaint paint, CellPaint[] painted)
    {
        CheckLength(grid, painted);
        if (count < 3) return false;

        float minX = xs[0], maxX = xs[0], minY = ys[0], maxY = ys[0];
        for (int i = 1; i < count; i++)
        {
            minX = Math.Min(minX, xs[i]);
            maxX = Math.Max(maxX, xs[i]);
            minY = Math.Min(minY, ys[i]);
            maxY = Math.Max(maxY, ys[i]);
        }

        bool changed = false;
        for (int row = grid.RowAt(minY); row <= grid.RowAt(maxY); row++)
        {
            for (int column = grid.ColumnAt(minX); column <= grid.ColumnAt(maxX); column++)
            {
                int cell = grid.IndexOf(column, row);
                grid.GetCenter(cell, out float x, out float y);
                if (!Inside(xs, ys, count, x, y)) continue;
                changed |= Set(painted, cell, paint);
            }
        }
        return changed;
    }

    public static bool Path(FogGrid grid, float[] xs, float[] ys, int count, bool closed, float halfWidth, CellPaint paint, CellPaint[] painted)
    {
        CheckLength(grid, painted);
        if (count < 1) return false;

        float radius = Math.Max(halfWidth, MinHalfWidth(grid));
        if (count == 1) return FogRules.PaintStroke(grid, xs[0], ys[0], xs[0], ys[0], radius, paint, painted);

        bool changed = false;
        for (int i = 0; i + 1 < count; i++)
            changed |= FogRules.PaintStroke(grid, xs[i], ys[i], xs[i + 1], ys[i + 1], radius, paint, painted);
        if (closed && count > 2)
            changed |= FogRules.PaintStroke(grid, xs[count - 1], ys[count - 1], xs[0], ys[0], radius, paint, painted);
        return changed;
    }

    public static float Snap(float value, float origin, float step)
    {
        if (step <= 0f) return value;
        return origin + (float)Math.Round((value - origin) / step) * step;
    }

    static bool Ring(FogGrid grid, float centerX, float centerY, float inner, float outer, CellPaint paint, CellPaint[] painted)
    {
        CheckLength(grid, painted);
        if (outer <= 0f) return false;

        float innerSquared = inner > 0f ? inner * inner : -1f;
        float outerSquared = outer * outer;
        bool changed = false;
        for (int row = grid.RowAt(centerY - outer); row <= grid.RowAt(centerY + outer); row++)
        {
            for (int column = grid.ColumnAt(centerX - outer); column <= grid.ColumnAt(centerX + outer); column++)
            {
                int cell = grid.IndexOf(column, row);
                grid.GetCenter(cell, out float x, out float y);
                float dx = x - centerX;
                float dy = y - centerY;
                float distanceSquared = dx * dx + dy * dy;
                if (distanceSquared > outerSquared || distanceSquared < innerSquared) continue;
                changed |= Set(painted, cell, paint);
            }
        }
        return changed;
    }

    static bool Inside(float[] xs, float[] ys, int count, float x, float y)
    {
        bool inside = false;
        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            if ((ys[i] > y) == (ys[j] > y)) continue;
            float crossX = xs[j] + (y - ys[j]) * (xs[i] - xs[j]) / (ys[i] - ys[j]);
            if (x < crossX) inside = !inside;
        }
        return inside;
    }

    static bool Set(CellPaint[] painted, int cell, CellPaint paint)
    {
        if (painted[cell] == paint) return false;
        painted[cell] = paint;
        return true;
    }

    static void CheckLength(FogGrid grid, CellPaint[] painted)
    {
        if (painted.Length != grid.Count) throw new ArgumentException($"Esperava {grid.Count} células, veio {painted.Length}.");
    }
}
