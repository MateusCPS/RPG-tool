using NUnit.Framework;

public class FogRulesTests
{
    readonly FogGrid grid = new FogGrid(1280, 640, 128);

    CellPaint[] Blank() => new CellPaint[grid.Count];

    int Cell(float x, float y) => grid.CellAt(x, y);

    [Test]
    public void PaintStroke_Dot_PaintsCircle()
    {
        CellPaint[] painted = Blank();

        bool changed = FogRules.PaintStroke(grid, 640f, 320f, 640f, 320f, 30f, CellPaint.Wall, painted);

        Assert.IsTrue(changed);
        Assert.AreEqual(CellPaint.Wall, painted[Cell(640f, 320f)]);
        Assert.AreEqual(CellPaint.Wall, painted[Cell(665f, 320f)]);
        Assert.AreEqual(CellPaint.None, painted[Cell(680f, 320f)]);
    }

    [Test]
    public void PaintStroke_FastLine_LeavesNoGaps()
    {
        CellPaint[] painted = Blank();

        FogRules.PaintStroke(grid, 100f, 300f, 900f, 300f, 10f, CellPaint.Wall, painted);

        for (float x = 105f; x < 900f; x += 10f)
            Assert.AreEqual(CellPaint.Wall, painted[Cell(x, 305f)]);
        Assert.AreEqual(CellPaint.None, painted[Cell(500f, 335f)]);
    }

    [Test]
    public void PaintStroke_SamePaintTwice_ReportsNoChange()
    {
        CellPaint[] painted = Blank();
        FogRules.PaintStroke(grid, 200f, 200f, 200f, 200f, 25f, CellPaint.Wall, painted);

        bool changed = FogRules.PaintStroke(grid, 200f, 200f, 200f, 200f, 25f, CellPaint.Wall, painted);

        Assert.IsFalse(changed);
    }

    [Test]
    public void PaintStroke_Eraser_BackToNone()
    {
        CellPaint[] painted = Blank();
        FogRules.PaintStroke(grid, 200f, 200f, 200f, 200f, 25f, CellPaint.Wall, painted);

        bool changed = FogRules.PaintStroke(grid, 200f, 200f, 200f, 200f, 25f, CellPaint.None, painted);

        Assert.IsTrue(changed);
        Assert.AreEqual(CellPaint.None, painted[Cell(200f, 200f)]);
    }

    [Test]
    public void PaintStroke_OutsideImage_ChangesNothing()
    {
        CellPaint[] painted = Blank();

        bool changed = FogRules.PaintStroke(grid, -500f, -500f, -400f, -500f, 20f, CellPaint.Wall, painted);

        Assert.IsFalse(changed);
    }

    [Test]
    public void PaintStroke_ZeroRadius_ChangesNothing()
    {
        CellPaint[] painted = Blank();

        bool changed = FogRules.PaintStroke(grid, 640f, 320f, 640f, 320f, 0f, CellPaint.Wall, painted);

        Assert.IsFalse(changed);
        Assert.AreEqual(CellPaint.None, painted[Cell(640f, 320f)]);
    }
}
