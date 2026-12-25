using System.Linq;
using NUnit.Framework;

public class SheetRulesTests
{
    [Test]
    public void Clean_NewSheet_KeepsDefaults()
    {
        CharacterSheet sheet = SheetRules.Clean(new CharacterSheet());
        Assert.AreEqual("Sem nome", sheet.Name);
        Assert.AreEqual(10, sheet.Hp);
        Assert.AreEqual(9f, sheet.Speed);
    }

    [TestCase(null, "Sem nome")]
    [TestCase("   ", "Sem nome")]
    [TestCase("  Thorin ", "Thorin")]
    public void CleanName_Text_TrimsAndNeverEmpty(string name, string expected) =>
        Assert.AreEqual(expected, SheetRules.CleanName(name));

    [Test]
    public void CleanName_TooLong_IsCut() =>
        Assert.AreEqual(SheetRules.MaxNameLength, SheetRules.CleanName(new string('a', 500)).Length);

    [TestCase(-5, 20, 0, 20)]
    [TestCase(30, 20, 20, 20)]
    [TestCase(5, 0, 1, 1)]
    [TestCase(99999, 99999, 9999, 9999)]
    public void Clean_Hp_StaysBetweenZeroAndMax(int hp, int maxHp, int expectedHp, int expectedMax)
    {
        CharacterSheet sheet = SheetRules.Clean(new CharacterSheet { Hp = hp, MaxHp = maxHp });
        Assert.AreEqual(expectedHp, sheet.Hp);
        Assert.AreEqual(expectedMax, sheet.MaxHp);
    }

    [TestCase(3, 4, 3)]
    [TestCase(9, 4, 4)]
    [TestCase(-1, 4, 0)]
    [TestCase(120, 0, 120)]
    public void Clean_Resource_RespectsMaxAndZeroMeansNoMax(int current, int max, int expected)
    {
        var sheet = new CharacterSheet();
        sheet.Resources.Add(new SheetResource { Name = "Magia", Current = current, Max = max });
        Assert.AreEqual(expected, SheetRules.Clean(sheet).Resources[0].Current);
    }

    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    [TestCase(-1f)]
    public void Clean_InvalidSpeed_GoesBackToDefault(float speed) =>
        Assert.AreEqual(9f, SheetRules.Clean(new CharacterSheet { Speed = speed }).Speed);

    [Test]
    public void Clean_MissingListsAndItems_BecomeEmpty()
    {
        var sheet = new CharacterSheet { Resources = null, Attributes = null, Sections = null };
        sheet.Rolls.Add(null);
        SheetRules.Clean(sheet);
        Assert.AreEqual(0, sheet.Resources.Count + sheet.Attributes.Count + sheet.Sections.Count + sheet.Rolls.Count);
    }

    [Test]
    public void Clean_TooManyItems_KeepsTheFirstOnes()
    {
        var sheet = new CharacterSheet();
        for (int i = 0; i < 200; i++) sheet.Attributes.Add(new SheetAttribute { Name = $"A{i}" });
        SheetRules.Clean(sheet);
        Assert.AreEqual(SheetRules.MaxItems, sheet.Attributes.Count);
        Assert.AreEqual("A0", sheet.Attributes.First().Name);
    }

    [Test]
    public void Clean_UnknownKindAndStatus_GoBackToDefault()
    {
        CharacterSheet sheet = SheetRules.Clean(new CharacterSheet { Kind = (SheetKind)9, Status = (SheetStatus)9 });
        Assert.AreEqual(SheetKind.Character, sheet.Kind);
        Assert.AreEqual(SheetStatus.Active, sheet.Status);
    }

    [Test]
    public void Clean_LongTexts_AreCut()
    {
        var sheet = new CharacterSheet();
        sheet.Rolls.Add(new SheetRoll { Name = new string('n', 500), Formula = new string('1', 500) });
        sheet.Sections.Add(new SheetSection { Title = null, Text = new string('t', 9000) });
        SheetRules.Clean(sheet);
        Assert.AreEqual(SheetRules.MaxLabelLength, sheet.Rolls[0].Name.Length);
        Assert.AreEqual(SheetRules.MaxFormulaLength, sheet.Rolls[0].Formula.Length);
        Assert.AreEqual(SheetRules.MaxSectionLength, sheet.Sections[0].Text.Length);
        Assert.AreEqual("", sheet.Sections[0].Title);
    }
}
