using NUnit.Framework;

public class WallShapesTests
{
    static FogGrid Grid() => new FogGrid(100, 100, 10);

    static bool IsWall(FogGrid grid, CellPaint[] painted, int column, int row) =>
        painted[grid.IndexOf(column, row)] == CellPaint.Wall;

    static int CountWalls(CellPaint[] painted)
    {
        int count = 0;
        foreach (CellPaint paint in painted)
            if (paint == CellPaint.Wall) count++;
        return count;
    }

    [Test]
    public void FillRectangle_PaintsCellsWithCenterInside()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];

        Assert.IsTrue(WallShapes.FillRectangle(grid, 20f, 20f, 50f, 40f, CellPaint.Wall, painted));

        Assert.AreEqual(6, CountWalls(painted));
        Assert.IsTrue(IsWall(grid, painted, 2, 2));
        Assert.IsTrue(IsWall(grid, painted, 4, 3));
        Assert.IsFalse(IsWall(grid, painted, 5, 3));
        Assert.IsFalse(IsWall(grid, painted, 2, 4));
    }

    [Test]
    public void FillRectangle_CornersInAnyOrder_SameCells()
    {
        FogGrid grid = Grid();
        var first = new CellPaint[grid.Count];
        var second = new CellPaint[grid.Count];

        WallShapes.FillRectangle(grid, 20f, 20f, 50f, 40f, CellPaint.Wall, first);
        WallShapes.FillRectangle(grid, 50f, 40f, 20f, 20f, CellPaint.Wall, second);

        CollectionAssert.AreEqual(first, second);
    }

    [Test]
    public void FillRectangle_OutsideGrid_ChangesNothing()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];
        Assert.IsFalse(WallShapes.FillRectangle(grid, 200f, 200f, 300f, 300f, CellPaint.Wall, painted));
    }

    [Test]
    public void FillRectangle_Eraser_ClearsInside()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];
        WallShapes.FillRectangle(grid, 0f, 0f, 100f, 100f, CellPaint.Wall, painted);

        Assert.IsTrue(WallShapes.FillRectangle(grid, 20f, 20f, 50f, 40f, CellPaint.None, painted));

        Assert.AreEqual(94, CountWalls(painted));
        Assert.IsFalse(IsWall(grid, painted, 3, 3));
    }

    [Test]
    public void FillRectangle_SameShapeTwice_SecondChangesNothing()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];
        WallShapes.FillRectangle(grid, 20f, 20f, 50f, 40f, CellPaint.Wall, painted);
        Assert.IsFalse(WallShapes.FillRectangle(grid, 20f, 20f, 50f, 40f, CellPaint.Wall, painted));
    }

    [Test]
    public void RectangleOutline_LeavesInsideFree()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];

        WallShapes.RectangleOutline(grid, 20f, 20f, 80f, 80f, 0f, CellPaint.Wall, painted);

        Assert.IsTrue(IsWall(grid, painted, 2, 5));
        Assert.IsTrue(IsWall(grid, painted, 7, 5));
        Assert.IsTrue(IsWall(grid, painted, 5, 2));
        Assert.IsTrue(IsWall(grid, painted, 5, 7));
        Assert.IsFalse(IsWall(grid, painted, 5, 5));
        Assert.IsFalse(IsWall(grid, painted, 0, 0));
    }

    [Test]
    public void FillCircle_PaintsByDistanceFromCenter()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];

        WallShapes.FillCircle(grid, 50f, 50f, 16f, CellPaint.Wall, painted);

        Assert.IsTrue(IsWall(grid, painted, 4, 4));
        Assert.IsTrue(IsWall(grid, painted, 5, 5));
        Assert.IsTrue(IsWall(grid, painted, 3, 4));
        Assert.IsFalse(IsWall(grid, painted, 3, 3));
        Assert.IsFalse(IsWall(grid, painted, 7, 5));
    }

    [Test]
    public void CircleOutline_LeavesCenterFree()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];

        WallShapes.CircleOutline(grid, 50f, 50f, 35f, 0f, CellPaint.Wall, painted);

        Assert.IsFalse(IsWall(grid, painted, 4, 4));
        Assert.IsFalse(IsWall(grid, painted, 5, 5));
        Assert.IsTrue(IsWall(grid, painted, 8, 5));
        Assert.IsTrue(IsWall(grid, painted, 5, 1));
    }

    [Test]
    public void FillPolygon_Triangle_PaintsInsideOnly()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];
        float[] xs = { 10f, 90f, 10f };
        float[] ys = { 10f, 10f, 90f };

        Assert.IsTrue(WallShapes.FillPolygon(grid, xs, ys, 3, CellPaint.Wall, painted));

        Assert.IsTrue(IsWall(grid, painted, 1, 1));
        Assert.IsTrue(IsWall(grid, painted, 3, 3));
        Assert.IsFalse(IsWall(grid, painted, 7, 7));
        Assert.IsFalse(IsWall(grid, painted, 9, 9));
    }

    [Test]
    public void FillPolygon_LessThanThreePoints_ChangesNothing()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];
        Assert.IsFalse(WallShapes.FillPolygon(grid, new[] { 10f, 90f }, new[] { 10f, 90f }, 2, CellPaint.Wall, painted));
    }

    [Test]
    public void Path_Open_DoesNotCloseTheShape()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];
        float[] xs = { 15f, 85f, 85f };
        float[] ys = { 15f, 15f, 85f };

        WallShapes.Path(grid, xs, ys, 3, false, 0f, CellPaint.Wall, painted);

        Assert.IsTrue(IsWall(grid, painted, 4, 1));
        Assert.IsTrue(IsWall(grid, painted, 8, 5));
        Assert.IsFalse(IsWall(grid, painted, 4, 4));
    }

    [Test]
    public void Path_Closed_ConnectsLastToFirst()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];
        float[] xs = { 15f, 85f, 85f };
        float[] ys = { 15f, 15f, 85f };

        WallShapes.Path(grid, xs, ys, 3, true, 0f, CellPaint.Wall, painted);

        Assert.IsTrue(IsWall(grid, painted, 4, 4));
    }

    [Test]
    public void Path_ThinDiagonalWall_BlocksVisionAcross()
    {
        FogGrid grid = Grid();
        var painted = new CellPaint[grid.Count];
        float[] xs = { 0f, 100f };
        float[] ys = { 3f, 97f };

        WallShapes.Path(grid, xs, ys, 2, false, 0f, CellPaint.Wall, painted);

        for (int i = 1; i < 9; i++)
        {
            float x = i * 10f + 5f;
            Assert.IsFalse(VisionRules.ClearLine(grid, painted, x, 2f, 2f, x), $"A visão passou pela parede na linha {i}.");
        }
    }

    [TestCase(1.4f, 0f, 1.5f, 1.5f)]
    [TestCase(0.7f, 0f, 1.5f, 0f)]
    [TestCase(-0.8f, 0f, 1.5f, -1.5f)]
    [TestCase(3.1f, -22.5f, 1.5f, 3f)]
    [TestCase(2.3f, 0f, 0f, 2.3f)]
    public void Snap_GoesToNearestStep(float value, float origin, float step, float expected)
    {
        Assert.AreEqual(expected, WallShapes.Snap(value, origin, step), 0.0001);
    }
}
