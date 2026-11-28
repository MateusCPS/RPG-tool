using System;

public static class PanelLayoutRules
{
    public static float ShiftInside(float min, float max, float boundMin, float boundMax)
    {
        if (max - min >= boundMax - boundMin) return boundMin - min;
        if (min < boundMin) return boundMin - min;
        if (max > boundMax) return boundMax - max;
        return 0f;
    }

    public static float ClampSize(float size, float minSize, float maxSize) =>
        Math.Min(Math.Max(size, minSize), Math.Max(minSize, maxSize));
}
