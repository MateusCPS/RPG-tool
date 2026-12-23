public readonly struct MapSpace
{
    public MapSpace(int imageWidth, int imageHeight, float pixelsPerCell, float cellSize)
    {
        ImageWidth = imageWidth;
        ImageHeight = imageHeight;
        PixelsPerMeter = pixelsPerCell / cellSize;
    }

    public int ImageWidth { get; }
    public int ImageHeight { get; }
    public float PixelsPerMeter { get; }

    public float ToPixelX(float x) => x * PixelsPerMeter + ImageWidth / 2f;

    public float ToPixelY(float z) => z * PixelsPerMeter + ImageHeight / 2f;

    public float ToPixels(float meters) => meters * PixelsPerMeter;
}
