using System.Collections.Generic;
using NUnit.Framework;

public class FogRulesTests
{
    readonly FogGrid grid = new FogGrid(1280, 640, 128);

    FogMode[] Modes(FogMode defaultMode, params FogArea[] areas)
    {
        var modes = new FogMode[grid.Count];
        FogRules.PaintModes(grid, defaultMode, new List<FogArea>(areas), modes);
        return modes;
    }

    FogMode At(FogMode[] modes, float x, float y) => modes[grid.CellAt(x, y)];

    [Test]
    public void PaintModes_NoAreas_AllDefault()
    {
        FogMode[] modes = Modes(FogMode.Outline);

        Assert.AreEqual(FogMode.Outline, At(modes, 5f, 5f));
        Assert.AreEqual(FogMode.Outline, At(modes, 1275f, 635f));
    }

    [Test]
    public void PaintModes_InsideArea_UsesAreaMode()
    {
        FogMode[] modes = Modes(FogMode.Open, new FogArea(1, 100, 100, 200, 100, FogMode.Hidden));

        Assert.AreEqual(FogMode.Hidden, At(modes, 150f, 150f));
        Assert.AreEqual(FogMode.Open, At(modes, 50f, 50f));
    }

    [Test]
    public void PaintModes_SmallerAreaInsideBigger_SmallerWins()
    {
        FogMode[] modes = Modes(FogMode.Open,
            new FogArea(1, 400, 200, 100, 100, FogMode.Open),
            new FogArea(2, 0, 0, 1280, 640, FogMode.Outline));

        Assert.AreEqual(FogMode.Open, At(modes, 450f, 250f));
        Assert.AreEqual(FogMode.Outline, At(modes, 50f, 50f));
    }

    [Test]
    public void PaintModes_SameSize_LaterWins()
    {
        FogMode[] modes = Modes(FogMode.Open,
            new FogArea(1, 100, 100, 100, 100, FogMode.Outline),
            new FogArea(2, 100, 100, 100, 100, FogMode.Hidden));

        Assert.AreEqual(FogMode.Hidden, At(modes, 150f, 150f));
    }

    [Test]
    public void PaintModes_EmptyArea_IsIgnored()
    {
        FogMode[] modes = Modes(FogMode.Open, new FogArea(1, 100, 100, 0, 50, FogMode.Hidden));

        Assert.AreEqual(FogMode.Open, At(modes, 100f, 100f));
    }

    [Test]
    public void AddVision_InsideRadius_Visible()
    {
        var visible = new bool[grid.Count];

        FogRules.AddVision(grid, 640f, 320f, 50f, visible);

        Assert.IsTrue(visible[grid.CellAt(640f, 320f)]);
        Assert.IsTrue(visible[grid.CellAt(675f, 320f)]);
        Assert.IsFalse(visible[grid.CellAt(700f, 320f)]);
        Assert.IsFalse(visible[grid.CellAt(680f, 360f)]);
    }

    [Test]
    public void AddVision_TwoTokens_AddsBoth()
    {
        var visible = new bool[grid.Count];

        FogRules.AddVision(grid, 100f, 100f, 30f, visible);
        FogRules.AddVision(grid, 1000f, 500f, 30f, visible);

        Assert.IsTrue(visible[grid.CellAt(100f, 100f)]);
        Assert.IsTrue(visible[grid.CellAt(1000f, 500f)]);
        Assert.IsFalse(visible[grid.CellAt(550f, 300f)]);
    }

    [Test]
    public void AddVision_ZeroRadius_SeesNothing()
    {
        var visible = new bool[grid.Count];

        FogRules.AddVision(grid, 640f, 320f, 0f, visible);

        Assert.IsFalse(visible[grid.CellAt(640f, 320f)]);
    }

    [Test]
    public void MarkExplored_SeenInOutline_StaysExplored()
    {
        FogMode[] modes = Modes(FogMode.Outline);
        var visible = new bool[grid.Count];
        var explored = new bool[grid.Count];
        FogRules.AddVision(grid, 640f, 320f, 40f, visible);

        bool changed = FogRules.MarkExplored(modes, visible, explored);
        var nowVisible = new bool[grid.Count];
        bool changedAgain = FogRules.MarkExplored(modes, nowVisible, explored);

        Assert.IsTrue(changed);
        Assert.IsFalse(changedAgain);
        Assert.IsTrue(explored[grid.CellAt(640f, 320f)]);
    }

    [Test]
    public void MarkExplored_SeenInOpen_NotExplored()
    {
        FogMode[] modes = Modes(FogMode.Open);
        var visible = new bool[grid.Count];
        var explored = new bool[grid.Count];
        FogRules.AddVision(grid, 640f, 320f, 40f, visible);

        bool changed = FogRules.MarkExplored(modes, visible, explored);

        Assert.IsFalse(changed);
        Assert.IsFalse(explored[grid.CellAt(640f, 320f)]);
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
        FogMode[] modes = Modes(FogMode.Hidden);

        Assert.IsFalse(FogRules.CanLoadTile(grid, 0, 0, 1024, 640, modes, new bool[grid.Count], new bool[grid.Count]));
    }

    [Test]
    public void CanLoadTile_OneOpenCell_True()
    {
        FogMode[] modes = Modes(FogMode.Hidden, new FogArea(1, 1000, 600, 10, 10, FogMode.Open));

        Assert.IsTrue(FogRules.CanLoadTile(grid, 0, 0, 1024, 640, modes, new bool[grid.Count], new bool[grid.Count]));
        Assert.IsFalse(FogRules.CanLoadTile(grid, 1024, 0, 256, 640, modes, new bool[grid.Count], new bool[grid.Count]));
    }

    [Test]
    public void CanLoadTile_VisibleCell_True()
    {
        FogMode[] modes = Modes(FogMode.Hidden);
        var visible = new bool[grid.Count];
        FogRules.AddVision(grid, 1100f, 300f, 20f, visible);

        Assert.IsFalse(FogRules.CanLoadTile(grid, 0, 0, 1024, 640, modes, visible, new bool[grid.Count]));
        Assert.IsTrue(FogRules.CanLoadTile(grid, 1024, 0, 256, 640, modes, visible, new bool[grid.Count]));
    }

    [Test]
    public void CanLoadTile_ExploredCell_True()
    {
        FogMode[] modes = Modes(FogMode.Hidden);
        var explored = new bool[grid.Count];
        explored[grid.CellAt(500f, 500f)] = true;

        Assert.IsTrue(FogRules.CanLoadTile(grid, 0, 0, 1024, 640, modes, new bool[grid.Count], explored));
    }
}
