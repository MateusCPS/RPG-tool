using System;

public readonly struct VisionShape
{
    readonly float dirX;
    readonly float dirY;
    readonly float nearSquared;
    readonly float rangeSquared;
    readonly float cosHalf;
    readonly bool hasCone;
    readonly bool fullTurn;

    public VisionShape(float x, float y, float facingDegrees, float near, float angleDegrees, float range)
    {
        X = x;
        Y = y;
        double radians = facingDegrees * Math.PI / 180.0;
        dirX = (float)Math.Sin(radians);
        dirY = (float)Math.Cos(radians);
        nearSquared = Math.Max(0f, near) * Math.Max(0f, near);
        rangeSquared = Math.Max(0f, range) * Math.Max(0f, range);
        hasCone = angleDegrees > 0f && range > 0f;
        fullTurn = angleDegrees >= 360f;
        cosHalf = (float)Math.Cos(Math.Min(angleDegrees, 360f) * 0.5 * Math.PI / 180.0);
        Reach = Math.Max(Math.Max(0f, near), hasCone ? range : 0f);
    }

    public float X { get; }
    public float Y { get; }
    public float Reach { get; }

    public bool Contains(float px, float py)
    {
        float dx = px - X;
        float dy = py - Y;
        float distanceSquared = dx * dx + dy * dy;
        if (distanceSquared <= nearSquared) return true;
        if (!hasCone || distanceSquared > rangeSquared) return false;
        if (fullTurn) return true;

        float along = dx * dirX + dy * dirY;
        float limit = cosHalf * cosHalf * distanceSquared;
        if (cosHalf >= 0f) return along >= 0f && along * along >= limit;
        return along >= 0f || along * along <= limit;
    }
}
