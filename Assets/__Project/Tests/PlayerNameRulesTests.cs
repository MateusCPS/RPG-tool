using NUnit.Framework;

public class PlayerNameRulesTests
{
    [Test]
    public void Key_SameNameDifferentCaseAndSpaces_ReturnsSameKey()
    {
        Assert.AreEqual(PlayerNameRules.Key("Ana"), PlayerNameRules.Key("  ana "));
    }

    [Test]
    public void Key_DifferentNames_ReturnsDifferentKeys()
    {
        Assert.AreNotEqual(PlayerNameRules.Key("Ana"), PlayerNameRules.Key("Bruno"));
    }

    [Test]
    public void Key_Null_ReturnsEmpty()
    {
        Assert.AreEqual("", PlayerNameRules.Key(null));
    }
}
