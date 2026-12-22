using System;

public static class TokenFacing
{
    public static float Normalize(float degrees)
    {
        float result = degrees % 360f;
        return result < 0f ? result + 360f : result;
    }

    public static float Toward(float fromX, float fromZ, float toX, float toZ, float current)
    {
        float dx = toX - fromX;
        float dz = toZ - fromZ;
        if (dx * dx + dz * dz < 1e-6f) return current;
        return Normalize((float)(Math.Atan2(dx, dz) * (180.0 / Math.PI)));
    }
}
