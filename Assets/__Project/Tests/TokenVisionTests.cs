using NUnit.Framework;

public class TokenVisionTests
{
    static readonly TokenVision Table = new TokenVision(3f, 120f, 18f);

    [Test]
    public void Resolve_AllDefault_UsesTable()
    {
        TokenVision vision = TokenVision.Resolve(TokenVision.UseDefault, TokenVision.UseDefault, TokenVision.UseDefault, Table);
        Assert.AreEqual(3f, vision.Near);
        Assert.AreEqual(120f, vision.Angle);
        Assert.AreEqual(18f, vision.Range);
    }

    [Test]
    public void Resolve_OwnValues_KeepsOwn()
    {
        TokenVision vision = TokenVision.Resolve(1.5f, 90f, 30f, Table);
        Assert.AreEqual(1.5f, vision.Near);
        Assert.AreEqual(90f, vision.Angle);
        Assert.AreEqual(30f, vision.Range);
    }

    [Test]
    public void Resolve_Zero_IsOwnValueNotDefault()
    {
        TokenVision vision = TokenVision.Resolve(0f, TokenVision.UseDefault, 0f, Table);
        Assert.AreEqual(0f, vision.Near);
        Assert.AreEqual(120f, vision.Angle);
        Assert.AreEqual(0f, vision.Range);
    }

    [TestCase(-5f, TokenVision.UseDefault)]
    [TestCase(float.NaN, TokenVision.UseDefault)]
    [TestCase(12f, 12f)]
    [TestCase(9999f, TokenVision.MaxDistance)]
    [TestCase(float.PositiveInfinity, TokenVision.MaxDistance)]
    public void ClampDistance_Values_StayInRange(float value, float expected)
    {
        Assert.AreEqual(expected, TokenVision.ClampDistance(value));
    }

    [TestCase(400f, TokenVision.MaxAngle)]
    [TestCase(-1f, TokenVision.UseDefault)]
    [TestCase(90f, 90f)]
    public void ClampAngle_Values_StayInRange(float value, float expected)
    {
        Assert.AreEqual(expected, TokenVision.ClampAngle(value));
    }

    [TestCase("", TokenVision.UseDefault)]
    [TestCase("   ", TokenVision.UseDefault)]
    [TestCase("12", 12f)]
    [TestCase("1,5", 1.5f)]
    [TestCase("1.5", 1.5f)]
    [TestCase(" 7 ", 7f)]
    public void TryParse_ValidText_Parses(string text, float expected)
    {
        Assert.IsTrue(TokenVision.TryParse(text, out float value));
        Assert.AreEqual(expected, value);
    }

    [TestCase("-3")]
    [TestCase("abc")]
    [TestCase("1,2,3")]
    public void TryParse_InvalidText_Fails(string text)
    {
        Assert.IsFalse(TokenVision.TryParse(text, out _));
    }
}
