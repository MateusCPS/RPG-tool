using NUnit.Framework;

public class DiceFormulaTests
{
    [TestCase("1d20+5", "1d20 + 5")]
    [TestCase("2d6", "2d6")]
    [TestCase("4d6kh3", "4d6kh3")]
    [TestCase("2d20kl1 - 1", "2d20kl1 - 1")]
    [TestCase("d20", "1d20")]
    [TestCase("D20", "1d20")]
    [TestCase("2d20kh", "2d20kh1")]
    [TestCase("2d20k1", "2d20kh1")]
    [TestCase("  1d8 +1d6+ 3 ", "1d8 + 1d6 + 3")]
    [TestCase("10-1d4", "10 - 1d4")]
    [TestCase("3d6kh3", "3d6")]
    [TestCase("100d1000", "100d1000")]
    public void TryParse_ValidFormula_ReadsIt(string text, string expected)
    {
        Assert.IsTrue(DiceFormula.TryParse(text, out DiceFormula formula));
        Assert.AreEqual(expected, formula.ToString());
    }

    [TestCase("")]
    [TestCase("oi")]
    [TestCase("5")]
    [TestCase("2+3")]
    [TestCase("1d20+")]
    [TestCase("+1d20")]
    [TestCase("1d20 5")]
    [TestCase("1d")]
    [TestCase("d")]
    [TestCase("0d6")]
    [TestCase("1d1")]
    [TestCase("1d0")]
    [TestCase("2d6kh3")]
    [TestCase("2d6kh0")]
    [TestCase("1d20 de novo?")]
    [TestCase("1d8 ou 2d6?")]
    [TestCase("101d6")]
    [TestCase("60d6+60d6")]
    [TestCase("1d1001")]
    [TestCase("1d20+10000")]
    [TestCase("99999999999d99999999999")]
    [TestCase("4294967297d6")]
    [TestCase("1d4294967302")]
    public void TryParse_AnythingElse_ReturnsFalse(string text)
    {
        Assert.IsFalse(DiceFormula.TryParse(text, out DiceFormula formula));
        Assert.IsNull(formula);
    }

    [Test]
    public void TryParse_Null_ReturnsFalse()
    {
        Assert.IsFalse(DiceFormula.TryParse(null, out _));
    }

    [Test]
    public void DiceCount_SeveralTerms_CountsOnlyDice()
    {
        DiceFormula.TryParse("2d6 + 1d8 + 4", out DiceFormula formula);
        Assert.AreEqual(3, formula.DiceCount);
    }
}
