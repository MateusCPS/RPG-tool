public struct FogArea
{
    public FogArea(int id, int x, int y, int width, int height, FogMode mode)
    {
        Id = id;
        X = x;
        Y = y;
        Width = width;
        Height = height;
        Mode = mode;
    }

    public int Id;
    public int X;
    public int Y;
    public int Width;
    public int Height;
    public FogMode Mode;

    public long Size => (long)Width * Height;

    public bool Contains(float x, float y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
}
