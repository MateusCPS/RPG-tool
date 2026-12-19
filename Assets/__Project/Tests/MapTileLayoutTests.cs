using System;
using System.Collections.Generic;
using NUnit.Framework;

public class MapTileLayoutTests
{
    const int Tile = 1024;
    readonly List<int> visible = new List<int>();

    [Test]
    public void Constructor_ExactMultiple_CountsTiles()
    {
        var layout = new MapTileLayout(2048, 1024, Tile);

        Assert.AreEqual(2, layout.Columns);
        Assert.AreEqual(1, layout.Rows);
        Assert.AreEqual(2, layout.Count);
    }

    [Test]
    public void Constructor_Remainder_AddsSmallerTile()
    {
        var layout = new MapTileLayout(2500, 1000, Tile);

        Assert.AreEqual(3, layout.Columns);
        Assert.AreEqual(1, layout.Rows);
    }

    [TestCase(0, 100, Tile)]
    [TestCase(100, 0, Tile)]
    [TestCase(100, 100, 0)]
    public void Constructor_ZeroSize_Throws(int width, int height, int tileSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MapTileLayout(width, height, tileSize));
    }

    [Test]
    public void GetRect_LastColumn_IsNarrower()
    {
        var layout = new MapTileLayout(2500, 1000, Tile);

        layout.GetRect(2, out int x, out int y, out int width, out int height);

        Assert.AreEqual(2048, x);
        Assert.AreEqual(0, y);
        Assert.AreEqual(452, width);
        Assert.AreEqual(1000, height);
    }

    [Test]
    public void GetRect_SecondRow_StartsAtTileSize()
    {
        var layout = new MapTileLayout(2048, 2048, Tile);

        layout.GetRect(2, out int x, out int y, out int width, out int height);

        Assert.AreEqual(0, x);
        Assert.AreEqual(Tile, y);
        Assert.AreEqual(Tile, width);
        Assert.AreEqual(Tile, height);
    }

    [Test]
    public void CollectVisible_InsideOneTile_ReturnsThatTile()
    {
        var layout = new MapTileLayout(4096, 4096, Tile);

        layout.CollectVisible(100, 100, 500, 500, 0, visible);

        CollectionAssert.AreEqual(new[] { 0 }, visible);
    }

    [Test]
    public void CollectVisible_AcrossTwoColumns_ReturnsBoth()
    {
        var layout = new MapTileLayout(4096, 4096, Tile);

        layout.CollectVisible(900, 100, 1100, 200, 0, visible);

        CollectionAssert.AreEqual(new[] { 0, 1 }, visible);
    }

    [Test]
    public void CollectVisible_EdgeOnBoundary_StaysInFirstTile()
    {
        var layout = new MapTileLayout(4096, 4096, Tile);

        layout.CollectVisible(0, 0, Tile, Tile, 0, visible);

        CollectionAssert.AreEqual(new[] { 0 }, visible);
    }

    [Test]
    public void CollectVisible_WithMargin_AddsNeighbours()
    {
        var layout = new MapTileLayout(4096, 4096, Tile);

        layout.CollectVisible(1100, 1100, 1200, 1200, 1, visible);

        CollectionAssert.AreEqual(new[] { 0, 1, 2, 4, 5, 6, 8, 9, 10 }, visible);
    }

    [Test]
    public void CollectVisible_MarginAtCorner_ClampsToMap()
    {
        var layout = new MapTileLayout(4096, 4096, Tile);

        layout.CollectVisible(10, 10, 20, 20, 1, visible);

        CollectionAssert.AreEqual(new[] { 0, 1, 4, 5 }, visible);
    }

    [TestCase(-500f, -500f, -10f, -10f)]
    [TestCase(5000f, 100f, 6000f, 200f)]
    [TestCase(100f, 100f, 100f, 200f)]
    public void CollectVisible_OutsideMapOrEmpty_ReturnsNothing(float minX, float minY, float maxX, float maxY)
    {
        var layout = new MapTileLayout(4096, 4096, Tile);

        Assert.AreEqual(0, layout.CollectVisible(minX, minY, maxX, maxY, 1, visible));
        Assert.AreEqual(0, visible.Count);
    }

    [Test]
    public void CollectVisible_WholeMapInView_ReturnsAll()
    {
        var layout = new MapTileLayout(4096, 4096, Tile);

        Assert.AreEqual(16, layout.CollectVisible(-100, -100, 5000, 5000, 0, visible));
    }

    [Test]
    public void CollectVisible_CalledAgain_ReplacesPreviousResult()
    {
        var layout = new MapTileLayout(4096, 4096, Tile);
        layout.CollectVisible(-100, -100, 5000, 5000, 0, visible);

        layout.CollectVisible(3100, 3100, 3200, 3200, 0, visible);

        CollectionAssert.AreEqual(new[] { 15 }, visible);
    }

    [TestCase(0.4f, false)]
    [TestCase(0.5f, true)]
    [TestCase(2f, true)]
    public void ShouldUseTiles_ScreenPixels_ComparesWithThreshold(float screenPixels, bool expected)
    {
        Assert.AreEqual(expected, MapTileLayout.ShouldUseTiles(screenPixels, 0.5f));
    }
}
