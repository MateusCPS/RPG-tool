using NUnit.Framework;

public class MapSpaceTests
{
    [Test]
    public void ToPixel_WorldOrigin_IsImageCenter()
    {
        var space = new MapSpace(2000, 1000, 70f, 1.5f);

        Assert.AreEqual(1000f, space.ToPixelX(0f), 0.001f);
        Assert.AreEqual(500f, space.ToPixelY(0f), 0.001f);
    }

    [Test]
    public void ToPixel_OneSquareRight_MovesPixelsPerCell()
    {
        var space = new MapSpace(2000, 1000, 70f, 1.5f);

        Assert.AreEqual(1070f, space.ToPixelX(1.5f), 0.001f);
        Assert.AreEqual(430f, space.ToPixelY(-1.5f), 0.001f);
    }

    [Test]
    public void ToPixels_Recalibrated_RadiusFollowsScale()
    {
        var before = new MapSpace(1536, 1024, 128f, 1.5f);
        var after = new MapSpace(1536, 1024, 5f, 1.5f);

        Assert.AreEqual(18f / 1.5f * 128f, before.ToPixels(18f), 0.01f);
        Assert.AreEqual(18f / 1.5f * 5f, after.ToPixels(18f), 0.01f);
    }
}
