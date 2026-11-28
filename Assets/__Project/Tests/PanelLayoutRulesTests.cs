using NUnit.Framework;

public class PanelLayoutRulesTests
{
    [Test]
    public void ShiftInside_PanelInside_ReturnsZero()
    {
        Assert.AreEqual(0f, PanelLayoutRules.ShiftInside(10f, 20f, 0f, 100f), 0.001f);
    }

    [Test]
    public void ShiftInside_PastStart_PushesForward()
    {
        Assert.AreEqual(10f, PanelLayoutRules.ShiftInside(-10f, 20f, 0f, 100f), 0.001f);
    }

    [Test]
    public void ShiftInside_PastEnd_PushesBack()
    {
        Assert.AreEqual(-10f, PanelLayoutRules.ShiftInside(90f, 110f, 0f, 100f), 0.001f);
    }

    [Test]
    public void ShiftInside_BiggerThanArea_AlignsToStart()
    {
        Assert.AreEqual(10f, PanelLayoutRules.ShiftInside(-10f, 150f, 0f, 100f), 0.001f);
    }

    [Test]
    public void ClampSize_BelowMinimum_ReturnsMinimum()
    {
        Assert.AreEqual(220f, PanelLayoutRules.ClampSize(50f, 220f, 1000f), 0.001f);
    }

    [Test]
    public void ClampSize_BiggerThanArea_ReturnsArea()
    {
        Assert.AreEqual(1000f, PanelLayoutRules.ClampSize(1200f, 220f, 1000f), 0.001f);
    }
}