using System;
using System.Globalization;

public readonly struct TokenVision
{
    public const float UseDefault = -1f;
    public const float MaxDistance = 500f;
    public const float MaxAngle = 360f;

    public readonly float Near;
    public readonly float Angle;
    public readonly float Range;

    public TokenVision(float near, float angle, float range)
    {
        Near = near;
        Angle = angle;
        Range = range;
    }

    public static TokenVision Resolve(float near, float angle, float range, TokenVision defaults) =>
        new TokenVision(Pick(near, defaults.Near), Pick(angle, defaults.Angle), Pick(range, defaults.Range));

    public static float Pick(float own, float fallback) => own >= 0f ? own : fallback;

    public static float ClampDistance(float value) => Clamp(value, MaxDistance);
    public static float ClampAngle(float value) => Clamp(value, MaxAngle);

    static float Clamp(float value, float max)
    {
        if (float.IsNaN(value) || value < 0f) return UseDefault;
        return value > max ? max : value;
    }

    public static bool TryParse(string text, out float value)
    {
        value = UseDefault;
        if (string.IsNullOrWhiteSpace(text)) return true;

        string normalized = text.Trim().Replace(',', '.');
        if (!float.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed)) return false;
        if (float.IsNaN(parsed) || float.IsInfinity(parsed) || parsed < 0f) return false;

        value = parsed;
        return true;
    }
}
