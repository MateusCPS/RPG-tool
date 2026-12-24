using NUnit.Framework;

public class InitiativeRulesTests
{
    [TestCase("15", 15)]
    [TestCase(" 15 ", 15)]
    [TestCase("-2", -2)]
    [TestCase("0", 0)]
    [TestCase("999", 999)]
    public void TryRead_Number_IsTheValue(string text, int expected)
    {
        Assert.IsTrue(InitiativeRules.TryRead(text, out int value, out DiceFormula formula));
        Assert.AreEqual(expected, value);
        Assert.IsNull(formula);
    }

    [TestCase("1d20+3", "1d20 + 3")]
    [TestCase("2d20kh1", "2d20kh1")]
    [TestCase("", "1d20")]
    [TestCase("   ", "1d20")]
    public void TryRead_FormulaOrEmpty_IsARoll(string text, string expected)
    {
        Assert.IsTrue(InitiativeRules.TryRead(text, out _, out DiceFormula formula));
        Assert.AreEqual(expected, formula.ToString());
    }

    [Test]
    public void TryRead_Null_RollsTheDefault()
    {
        Assert.IsTrue(InitiativeRules.TryRead(null, out _, out DiceFormula formula));
        Assert.AreEqual("1d20", formula.ToString());
    }

    [TestCase("abc")]
    [TestCase("15,5")]
    [TestCase("1000")]
    [TestCase("-1000")]
    [TestCase("4294967297")]
    [TestCase("d")]
    public void TryRead_AnythingElse_IsRefused(string text)
    {
        Assert.IsFalse(InitiativeRules.TryRead(text, out _, out _));
    }

    [TestCase(100000, 999)]
    [TestCase(-100000, -999)]
    [TestCase(17, 17)]
    public void Limit_KeepsWhatFitsOnTheCard(int value, int expected)
    {
        Assert.AreEqual(expected, InitiativeRules.Limit(value));
    }
}
