using System;
using System.Collections.Generic;

public static class FogRules
{
    public static void PaintModes(FogGrid grid, FogMode defaultMode, IReadOnlyList<FogArea> areas, FogMode[] modes)
    {
        CheckLength(grid, modes.Length);
        for (int i = 0; i < modes.Length; i++) modes[i] = defaultMode;
        if (areas == null || areas.Count == 0) return;

        int[] order = new int[areas.Count];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        Array.Sort(order, (a, b) =>
        {
            int bySize = areas[b].Size.CompareTo(areas[a].Size);
            return bySize != 0 ? bySize : a.CompareTo(b);
        });

        foreach (int index in order)
        {
            FogArea area = areas[index];
            if (area.Width <= 0 || area.Height <= 0) continue;

            int lastColumn = grid.ColumnAt(area.X + area.Width - 1);
            int lastRow = grid.RowAt(area.Y + area.Height - 1);
            for (int row = grid.RowAt(area.Y); row <= lastRow; row++)
            {
                for (int column = grid.ColumnAt(area.X); column <= lastColumn; column++)
                {
                    int cell = grid.IndexOf(column, row);
                    grid.GetCenter(cell, out float x, out float y);
                    if (area.Contains(x, y)) modes[cell] = area.Mode;
                }
            }
        }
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
