using NUnit.Framework;

public class ChatRulesTests
{
    [Test]
    public void TryReadRoll_OnlyFormula_HasNoLabel()
    {
        Assert.IsTrue(ChatRules.TryReadRoll("1d20+5", out string label, out DiceFormula formula));
        Assert.AreEqual("", label);
        Assert.AreEqual("1d20 + 5", formula.ToString());
    }

    [Test]
    public void TryReadRoll_ReasonBeforeColon_BecomesLabel()
    {
        Assert.IsTrue(ChatRules.TryReadRoll("Ataque com espada : 1d20+5", out string label, out _));
        Assert.AreEqual("Ataque com espada", label);
    }

    [Test]
    public void TryReadRoll_ReasonWithColon_UsesTheLastOne()
    {
        Assert.IsTrue(ChatRules.TryReadRoll("Turno 2: ataque: 1d20", out string label, out _));
        Assert.AreEqual("Turno 2: ataque", label);
    }

    [TestCase("vou abrir a porta")]
    [TestCase("1d8 ou 2d6?")]
    [TestCase("a sessão é às 20:30")]
    [TestCase("1d20+5: ataque")]
    [TestCase("Ataque:")]
    public void TryReadRoll_Conversation_ReturnsFalse(string text)
    {
        Assert.IsFalse(ChatRules.TryReadRoll(text, out _, out _));
    }

    [Test]
    public void Clean_LineBreaksAndSpaces_BecomeOneLine()
    {
        Assert.AreEqual("oi  gente", ChatRules.Clean("  oi\r\ngente \n"));
        Assert.AreEqual("", ChatRules.Clean(null));
    }

    [Test]
    public void Clean_LongText_IsCut()
    {
        Assert.AreEqual(ChatRules.MaxLength, ChatRules.Clean(new string('a', 5000)).Length);
    }
}
