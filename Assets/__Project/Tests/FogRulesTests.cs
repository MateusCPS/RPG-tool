using NUnit.Framework;

public class FogRulesTests
{
    readonly FogGrid grid = new FogGrid(1280, 640, 128);

    FogPaint[] Blank() => new FogPaint[grid.Count];

    FogMode[] Resolve(FogPaint[] painted, FogMode defaultMode)
    {
        var modes = new FogMode[grid.Count];
        FogRules.Resolve(painted, defaultMode, modes);
        return modes;
    }

    int Cell(float x, float y) => grid.CellAt(x, y);

    [Test]
    public void Resolve_NoPaint_AllDefault()
    {
        FogMode[] modes = Resolve(Blank(), FogMode.Outline);

        Assert.AreEqual(FogMode.Outline, modes[Cell(5f, 5f)]);
        Assert.AreEqual(FogMode.Outline, modes[Cell(1275f, 635f)]);
    }

    [Test]
    public void Resolve_PaintedCell_KeepsModeWhenDefaultChanges()
    {
        FogPaint[] painted = Blank();
        painted[Cell(100f, 100f)] = FogPaint.Open;

        FogMode[] day = Resolve(painted, FogMode.Open);
        FogMode[] night = Resolve(painted, FogMode.Outline);

        Assert.AreEqual(FogMode.Open, night[Cell(100f, 100f)]);
        Assert.AreEqual(FogMode.Outline, night[Cell(500f, 500f)]);
        Assert.AreEqual(FogMode.Open, day[Cell(500f, 500f)]);
    }

    [TestCase(FogPaint.Open, FogMode.Open)]
    [TestCase(FogPaint.Outline, FogMode.Outline)]
    [TestCase(FogPaint.Hidden, FogMode.Hidden)]
    public void Resolve_EachPaint_MapsToMode(FogPaint paint, FogMode expected)
    {
        FogPaint[] painted = Blank();
        painted[0] = paint;

        Assert.AreEqual(expected, Resolve(painted, FogMode.Open)[0]);
    }

    [Test]
    public void PaintStroke_Dot_PaintsCircle()
    {
        FogPaint[] painted = Blank();

        bool changed = FogRules.PaintStroke(grid, 640f, 320f, 640f, 320f, 30f, FogPaint.Hidden, painted);

        Assert.IsTrue(changed);
        Assert.AreEqual(FogPaint.Hidden, painted[Cell(640f, 320f)]);
        Assert.AreEqual(FogPaint.Hidden, painted[Cell(665f, 320f)]);
        Assert.AreEqual(FogPaint.Default, painted[Cell(680f, 320f)]);
    }

    [Test]
    public void PaintStroke_FastLine_LeavesNoGaps()
    {
        FogPaint[] painted = Blank();

        FogRules.PaintStroke(grid, 100f, 300f, 900f, 300f, 10f, FogPaint.Open, painted);

        for (float x = 105f; x < 900f; x += 10f)
            Assert.AreEqual(FogPaint.Open, painted[Cell(x, 305f)]);
        Assert.AreEqual(FogPaint.Default, painted[Cell(500f, 335f)]);
    }

    [Test]
    public void PaintStroke_SamePaintTwice_ReportsNoChange()
    {
        FogPaint[] painted = Blank();
        FogRules.PaintStroke(grid, 200f, 200f, 200f, 200f, 25f, FogPaint.Outline, painted);

        bool changed = FogRules.PaintStroke(grid, 200f, 200f, 200f, 200f, 25f, FogPaint.Outline, painted);

        Assert.IsFalse(changed);
    }

    [Test]
    public void PaintStroke_Eraser_BackToDefault()
    {
        FogPaint[] painted = Blank();
        FogRules.PaintStroke(grid, 200f, 200f, 200f, 200f, 25f, FogPaint.Hidden, painted);

        FogRules.PaintStroke(grid, 200f, 200f, 200f, 200f, 25f, FogPaint.Default, painted);

        Assert.AreEqual(FogPaint.Default, painted[Cell(200f, 200f)]);
    }

    [Test]
    public void PaintStroke_OutsideImage_ChangesNothing()
    {
        FogPaint[] painted = Blank();

        bool changed = FogRules.PaintStroke(grid, -500f, -500f, -400f, -500f, 20f, FogPaint.Hidden, painted);

        Assert.IsFalse(changed);
    }

    [Test]
    public void AddVision_InsideRadius_Visible()
    {
        var visible = new bool[grid.Count];

        FogRules.AddVision(grid, 640f, 320f, 50f, visible);

        Assert.IsTrue(visible[Cell(640f, 320f)]);
        Assert.IsTrue(visible[Cell(675f, 320f)]);
        Assert.IsFalse(visible[Cell(700f, 320f)]);
        Assert.IsFalse(visible[Cell(680f, 360f)]);
    }

    [Test]
    public void AddVision_TwoTokens_AddsBoth()
    {
        var visible = new bool[grid.Count];

        FogRules.AddVision(grid, 100f, 100f, 30f, visible);
        FogRules.AddVision(grid, 1000f, 500f, 30f, visible);

        Assert.IsTrue(visible[Cell(100f, 100f)]);
        Assert.IsTrue(visible[Cell(1000f, 500f)]);
        Assert.IsFalse(visible[Cell(550f, 300f)]);
    }

    [Test]
    public void AddVision_ZeroRadius_SeesNothing()
    {
        var visible = new bool[grid.Count];

        FogRules.AddVision(grid, 640f, 320f, 0f, visible);

        Assert.IsFalse(visible[Cell(640f, 320f)]);
    }

    [Test]
    public void MarkExplored_SeenInOutline_StaysExplored()
    {
        FogMode[] modes = Resolve(Blank(), FogMode.Outline);
        var visible = new bool[grid.Count];
        var explored = new bool[grid.Count];
        FogRules.AddVision(grid, 640f, 320f, 40f, visible);

        bool changed = FogRules.MarkExplored(modes, visible, explored);
        bool changedAgain = FogRules.MarkExplored(modes, new bool[grid.Count], explored);

        Assert.IsTrue(changed);
        Assert.IsFalse(changedAgain);
        Assert.IsTrue(explored[Cell(640f, 320f)]);
    }

    [Test]
    public void MarkExplored_SeenInOpen_NotExplored()
    {
        FogMode[] modes = Resolve(Blank(), FogMode.Open);
        var visible = new bool[grid.Count];
        var explored = new bool[grid.Count];
        FogRules.AddVision(grid, 640f, 320f, 40f, visible);

        bool changed = FogRules.MarkExplored(modes, visible, explored);

        Assert.IsFalse(changed);
        Assert.IsFalse(explored[Cell(640f, 320f)]);
    }

    [TestCase(false, false, FogMode.Open, false, true)]
    [TestCase(false, false, FogMode.Outline, true, true)]
    [TestCase(false, false, FogMode.Outline, false, false)]
    [TestCase(false, false, FogMode.Hidden, false, false)]
    [TestCase(false, true, FogMode.Hidden, false, true)]
    [TestCase(true, false, FogMode.Open, true, false)]
    [TestCase(true, true, FogMode.Open, true, false)]
    public void CanSeeToken_Cases(bool hidden, bool isOwner, FogMode cellMode, bool cellVisible, bool expected)
    {
        Assert.AreEqual(expected, FogRules.CanSeeToken(hidden, isOwner, cellMode, cellVisible));
    }

    [Test]
    public void CanLoadTile_OnlyUnseenHidden_False()
    {
        FogMode[] modes = Resolve(Blank(), FogMode.Hidden);

        Assert.IsFalse(FogRules.CanLoadTile(grid, 0, 0, 1024, 640, modes, new bool[grid.Count], new bool[grid.Count]));
    }

    [Test]
    public void CanLoadTile_OneOpenCell_OnlyThatTile()
    {
        FogPaint[] painted = Blank();
        painted[Cell(1005f, 605f)] = FogPaint.Open;
        FogMode[] modes = Resolve(painted, FogMode.Hidden);

        Assert.IsTrue(FogRules.CanLoadTile(grid, 0, 0, 1024, 640, modes, new bool[grid.Count], new bool[grid.Count]));
        Assert.IsFalse(FogRules.CanLoadTile(grid, 1024, 0, 256, 640, modes, new bool[grid.Count], new bool[grid.Count]));
    }

    [Test]
    public void CanLoadTile_VisibleCell_True()
    {
        FogMode[] modes = Resolve(Blank(), FogMode.Hidden);
        var visible = new bool[grid.Count];
        FogRules.AddVision(grid, 1100f, 300f, 20f, visible);

        Assert.IsFalse(FogRules.CanLoadTile(grid, 0, 0, 1024, 640, modes, visible, new bool[grid.Count]));
        Assert.IsTrue(FogRules.CanLoadTile(grid, 1024, 0, 256, 640, modes, visible, new bool[grid.Count]));
    }

    [Test]
    public void CanLoadTile_ExploredCell_True()
    {
        FogMode[] modes = Resolve(Blank(), FogMode.Hidden);
        var explored = new bool[grid.Count];
        explored[Cell(500f, 500f)] = true;

        Assert.IsTrue(FogRules.CanLoadTile(grid, 0, 0, 1024, 640, modes, new bool[grid.Count], explored));
    }
}
