using System;
using NUnit.Framework;

public class FogGridTests
{
    [Test]
    public void Constructor_SquareMap_Uses128Cells()
    {
        var grid = new FogGrid(8192, 8192, 128);

        Assert.AreEqual(64, grid.CellSize);
        Assert.AreEqual(128, grid.Columns);
        Assert.AreEqual(128, grid.Rows);
    }

    [Test]
    public void Constructor_WideMap_ShortSideHasFewerRows()
    {
        var grid = new FogGrid(1536, 1024, 128);

        Assert.AreEqual(12, grid.CellSize);
        Assert.AreEqual(128, grid.Columns);
        Assert.AreEqual(86, grid.Rows);
    }

    [Test]
    public void Constructor_SmallMap_CellIsOnePixel()
    {
        var grid = new FogGrid(100, 50, 128);

        Assert.AreEqual(1, grid.CellSize);
        Assert.AreEqual(100, grid.Columns);
        Assert.AreEqual(50, grid.Rows);
    }

    [TestCase(0, 100, 128)]
    [TestCase(100, 0, 128)]
    [TestCase(100, 100, 0)]
    public void Constructor_ZeroSize_Throws(int width, int height, int maxCells)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FogGrid(width, height, maxCells));
    }

    [Test]
    public void CellAt_PointInside_FindsCell()
    {
        var grid = new FogGrid(1280, 640, 128);

        Assert.AreEqual(grid.IndexOf(3, 2), grid.CellAt(35f, 25f));
    }

    [Test]
    public void CellAt_PointOutside_ClampsToEdge()
    {
        var grid = new FogGrid(1280, 640, 128);

        Assert.AreEqual(grid.IndexOf(0, 0), grid.CellAt(-50f, -50f));
        Assert.AreEqual(grid.IndexOf(grid.Columns - 1, grid.Rows - 1), grid.CellAt(5000f, 5000f));
    }

    [Test]
    public void GetCenter_FirstCell_IsHalfACell()
    {
        var grid = new FogGrid(1280, 640, 128);

        grid.GetCenter(0, out float x, out float y);

        Assert.AreEqual(5f, x);
        Assert.AreEqual(5f, y);
    }
}
