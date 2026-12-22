using NUnit.Framework;

public class TokenFacingTests
{
    [TestCase(0f, 5f, 0f)]
    [TestCase(5f, 0f, 90f)]
    [TestCase(0f, -5f, 180f)]
    [TestCase(-5f, 0f, 270f)]
    [TestCase(1f, 1f, 45f)]
    public void Toward_Directions_MatchCompass(float toX, float toZ, float expected)
    {
        Assert.AreEqual(expected, TokenFacing.Toward(0f, 0f, toX, toZ, 0f), 0.001);
    }

    [Test]
    public void Toward_FromOtherPoint_UsesDifference()
    {
        Assert.AreEqual(90f, TokenFacing.Toward(10f, 10f, 13f, 10f, 0f), 0.001);
    }

    [Test]
    public void Toward_SamePoint_KeepsCurrent()
    {
        Assert.AreEqual(123f, TokenFacing.Toward(2f, 2f, 2f, 2f, 123f), 0.001);
    }

    [TestCase(-90f, 270f)]
    [TestCase(450f, 90f)]
    [TestCase(360f, 0f)]
    [TestCase(0f, 0f)]
    public void Normalize_Wraps(float input, float expected)
    {
        Assert.AreEqual(expected, TokenFacing.Normalize(input), 0.001);
    }
}
