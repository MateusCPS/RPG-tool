using System;

public static class VisionRules
{
    public static bool ClearLine(FogGrid grid, CellPaint[] painted, float x0, float y0, float x1, float y1)
    {
        if (grid == null || painted == null) return true;

        float size = grid.CellSize;
        float startX = x0 / size;
        float startY = y0 / size;
        float endX = x1 / size;
        float endY = y1 / size;

        int cellX = Floor(startX);
        int cellY = Floor(startY);
        int lastX = Floor(endX);
        int lastY = Floor(endY);

        float dx = endX - startX;
        float dy = endY - startY;
        int stepX = dx > 0f ? 1 : dx < 0f ? -1 : 0;
        int stepY = dy > 0f ? 1 : dy < 0f ? -1 : 0;
        float deltaX = stepX != 0 ? Math.Abs(1f / dx) : float.PositiveInfinity;
        float deltaY = stepY != 0 ? Math.Abs(1f / dy) : float.PositiveInfinity;
        float nextX = stepX > 0 ? (cellX + 1 - startX) * deltaX : stepX < 0 ? (startX - cellX) * deltaX : float.PositiveInfinity;
        float nextY = stepY > 0 ? (cellY + 1 - startY) * deltaY : stepY < 0 ? (startY - cellY) * deltaY : float.PositiveInfinity;

        int steps = Math.Abs(lastX - cellX) + Math.Abs(lastY - cellY);
        for (int i = 0; i < steps; i++)
        {
            bool moveX = cellY == lastY || (cellX != lastX && nextX < nextY);
            if (moveX)
            {
                cellX += stepX;
                nextX += deltaX;
            }
            else
            {
                cellY += stepY;
                nextY += deltaY;
            }

            if (cellX == lastX && cellY == lastY) return true;
            if (IsWall(grid, painted, cellX, cellY)) return false;
        }
        return true;
    }

    public static void MarkVisible(FogGrid grid, CellPaint[] painted, VisionShape shape, byte[] mask)
    {
        if (grid == null || mask == null || mask.Length != grid.Count) return;

        float size = grid.CellSize;
        int originX = Floor(shape.X / size);
        int originY = Floor(shape.Y / size);
        if (originX >= 0 && originY >= 0 && originX < grid.Columns && originY < grid.Rows)
            mask[grid.IndexOf(originX, originY)] = 255;

        int minX = Math.Max(0, Floor((shape.X - shape.Reach) / size));
        int maxX = Math.Min(grid.Columns - 1, Floor((shape.X + shape.Reach) / size));
        int minY = Math.Max(0, Floor((shape.Y - shape.Reach) / size));
        int maxY = Math.Min(grid.Rows - 1, Floor((shape.Y + shape.Reach) / size));

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                int index = grid.IndexOf(x, y);
                if (mask[index] != 0) continue;

                float centerX = (x + 0.5f) * size;
                float centerY = (y + 0.5f) * size;
                if (!shape.Contains(centerX, centerY)) continue;
                if (!ClearLine(grid, painted, shape.X, shape.Y, centerX, centerY)) continue;
                mask[index] = 255;
            }
        }
    }

    static bool IsWall(FogGrid grid, CellPaint[] painted, int x, int y)
    {
        if (x < 0 || y < 0 || x >= grid.Columns || y >= grid.Rows) return false;
        return painted[grid.IndexOf(x, y)] == CellPaint.Wall;
    }

    static int Floor(float value) => (int)Math.Floor(value);
}
