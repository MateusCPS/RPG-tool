using NUnit.Framework;

public class VisionRulesTests
{
    static FogGrid Grid() => new FogGrid(100, 100, 10);

    static CellPaint[] Walls(FogGrid grid, params int[] cells)
    {
        var painted = new CellPaint[grid.Count];
        for (int i = 0; i + 1 < cells.Length; i += 2) painted[grid.IndexOf(cells[i], cells[i + 1])] = CellPaint.Wall;
        return painted;
    }

    const byte Seen = 255;
    const byte Dark = 0;

    static float Center(int cell) => cell * 10f + 5f;

    [Test]
    public void Contains_NearCircle_SeesBehind()
    {
        var shape = new VisionShape(0f, 0f, 0f, 3f, 120f, 18f);
        Assert.IsTrue(shape.Contains(0f, -2.5f));
    }

    [Test]
    public void Contains_BehindOutsideNear_DoesNotSee()
    {
        var shape = new VisionShape(0f, 0f, 0f, 3f, 120f, 18f);
        Assert.IsFalse(shape.Contains(0f, -5f));
    }

    [Test]
    public void Contains_AheadInsideRange_Sees()
    {
        var shape = new VisionShape(0f, 0f, 0f, 3f, 120f, 18f);
        Assert.IsTrue(shape.Contains(0f, 17f));
        Assert.IsTrue(shape.Contains(8f, 10f));
    }

    [Test]
    public void Contains_AheadBeyondRange_DoesNotSee()
    {
        var shape = new VisionShape(0f, 0f, 0f, 3f, 120f, 18f);
        Assert.IsFalse(shape.Contains(0f, 18.5f));
    }

    [Test]
    public void Contains_OutsideConeSide_DoesNotSee()
    {
        var shape = new VisionShape(0f, 0f, 0f, 3f, 120f, 18f);
        Assert.IsFalse(shape.Contains(10f, 1f));
    }

    [Test]
    public void Contains_FacingRight_SeesRight()
    {
        var shape = new VisionShape(0f, 0f, 90f, 0f, 60f, 10f);
        Assert.IsTrue(shape.Contains(8f, 0f));
        Assert.IsFalse(shape.Contains(0f, 8f));
    }

    [Test]
    public void Contains_FullTurn_SeesAllAround()
    {
        var shape = new VisionShape(0f, 0f, 0f, 0f, 360f, 10f);
        Assert.IsTrue(shape.Contains(0f, -9f));
        Assert.IsTrue(shape.Contains(-9f, 0f));
    }

    [Test]
    public void Contains_WideCone_SeesSidesButNotBack()
    {
        var shape = new VisionShape(0f, 0f, 0f, 0f, 270f, 10f);
        Assert.IsTrue(shape.Contains(9f, 0f));
        Assert.IsTrue(shape.Contains(6f, -5f));
        Assert.IsFalse(shape.Contains(0f, -9f));
    }

    [Test]
    public void Contains_NoCone_OnlyNear()
    {
        var shape = new VisionShape(0f, 0f, 0f, 2f, 0f, 10f);
        Assert.IsTrue(shape.Contains(0f, 1.5f));
        Assert.IsFalse(shape.Contains(0f, 5f));
    }

    [Test]
    public void ClearLine_NoWalls_IsClear()
    {
        FogGrid grid = Grid();
        Assert.IsTrue(VisionRules.ClearLine(grid, Walls(grid), Center(0), Center(0), Center(9), Center(7)));
    }

    [Test]
    public void ClearLine_WallBetween_IsBlocked()
    {
        FogGrid grid = Grid();
        CellPaint[] painted = Walls(grid, 5, 5);
        Assert.IsFalse(VisionRules.ClearLine(grid, painted, Center(5), Center(2), Center(5), Center(8)));
    }

    [Test]
    public void ClearLine_WallOnTarget_IsSeen()
    {
        FogGrid grid = Grid();
        CellPaint[] painted = Walls(grid, 5, 8);
        Assert.IsTrue(VisionRules.ClearLine(grid, painted, Center(5), Center(2), Center(5), Center(8)));
    }

    [Test]
    public void ClearLine_StandingOnWall_StillSees()
    {
        FogGrid grid = Grid();
        CellPaint[] painted = Walls(grid, 5, 2);
        Assert.IsTrue(VisionRules.ClearLine(grid, painted, Center(5), Center(2), Center(5), Center(8)));
    }

    [Test]
    public void ClearLine_DiagonalThroughWall_IsBlocked()
    {
        FogGrid grid = Grid();
        CellPaint[] painted = Walls(grid, 4, 4);
        Assert.IsFalse(VisionRules.ClearLine(grid, painted, Center(1), Center(1), Center(7), Center(7)));
    }

    [Test]
    public void ClearLine_DiagonalBesideWall_IsClear()
    {
        FogGrid grid = Grid();
        CellPaint[] painted = Walls(grid, 6, 2);
        Assert.IsTrue(VisionRules.ClearLine(grid, painted, Center(1), Center(1), Center(7), Center(7)));
    }

    [Test]
    public void ClearLine_OutsideGrid_IsClear()
    {
        FogGrid grid = Grid();
        Assert.IsTrue(VisionRules.ClearLine(grid, Walls(grid, 0, 0), -50f, -50f, -20f, 150f));
    }

    [Test]
    public void MarkVisible_Corridor_WallHidesWhatIsBehind()
    {
        FogGrid grid = Grid();
        CellPaint[] painted = Walls(grid, 5, 5);
        var mask = new byte[grid.Count];
        var shape = new VisionShape(Center(5), Center(1), 0f, 5f, 60f, 100f);

        VisionRules.MarkVisible(grid, painted, shape, mask);

        Assert.AreEqual(Seen, mask[grid.IndexOf(5, 1)]);
        Assert.AreEqual(Seen, mask[grid.IndexOf(5, 4)]);
        Assert.AreEqual(Seen, mask[grid.IndexOf(5, 5)]);
        Assert.AreEqual(Dark, mask[grid.IndexOf(5, 7)]);
        Assert.AreEqual(Seen, mask[grid.IndexOf(7, 8)]);
    }

    [Test]
    public void MarkVisible_BehindToken_StaysDark()
    {
        FogGrid grid = Grid();
        var mask = new byte[grid.Count];
        var shape = new VisionShape(Center(5), Center(5), 0f, 5f, 90f, 40f);

        VisionRules.MarkVisible(grid, Walls(grid), shape, mask);

        Assert.AreEqual(Seen, mask[grid.IndexOf(5, 5)]);
        Assert.AreEqual(Seen, mask[grid.IndexOf(5, 8)]);
        Assert.AreEqual(Dark, mask[grid.IndexOf(5, 2)]);
    }

    [Test]
    public void MarkVisible_KeepsWhatWasMarked()
    {
        FogGrid grid = Grid();
        var mask = new byte[grid.Count];
        mask[grid.IndexOf(0, 0)] = 255;
        var shape = new VisionShape(Center(9), Center(9), 0f, 5f, 0f, 0f);

        VisionRules.MarkVisible(grid, Walls(grid), shape, mask);

        Assert.AreEqual(Seen, mask[grid.IndexOf(0, 0)]);
        Assert.AreEqual(Seen, mask[grid.IndexOf(9, 9)]);
    }

    [Test]
    public void MarkVisible_OriginOutsideGrid_MarksNothing()
    {
        FogGrid grid = Grid();
        var mask = new byte[grid.Count];
        var shape = new VisionShape(-500f, -500f, 0f, 5f, 120f, 50f);

        VisionRules.MarkVisible(grid, Walls(grid), shape, mask);

        foreach (byte value in mask) Assert.AreEqual(Dark, value);
    }
}
