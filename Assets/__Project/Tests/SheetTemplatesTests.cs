using System;
using NUnit.Framework;

public class SheetTemplatesTests
{
    [TestCase(SheetKind.Character, SheetTemplate.Blank)]
    [TestCase(SheetKind.Character, SheetTemplate.Dnd)]
    [TestCase(SheetKind.Character, SheetTemplate.Cthulhu)]
    [TestCase(SheetKind.Creature, SheetTemplate.Blank)]
    [TestCase(SheetKind.Creature, SheetTemplate.Dnd)]
    [TestCase(SheetKind.Creature, SheetTemplate.Cthulhu)]
    public void Create_AnyTemplate_KeepsKindAndPassesTheRules(SheetKind kind, SheetTemplate template)
    {
        CharacterSheet sheet = SheetTemplates.Create(kind, template);
        Assert.AreEqual(kind, sheet.Kind);
        string before = SheetSerializer.ToJson(sheet);
        Assert.AreEqual(before, SheetSerializer.ToJson(SheetRules.Clean(sheet)));
    }

    [TestCase(SheetTemplate.Dnd)]
    [TestCase(SheetTemplate.Cthulhu)]
    public void Create_AnyTemplate_AllFormulasCanBeRolled(SheetTemplate template)
    {
        foreach (SheetKind kind in Enum.GetValues(typeof(SheetKind)))
            foreach (SheetRoll roll in SheetTemplates.Create(kind, template).Rolls)
                Assert.IsTrue(DiceFormula.TryParse(roll.Formula, out _), roll.Formula);
    }

    [Test]
    public void Create_Blank_HasNoFields()
    {
        CharacterSheet sheet = SheetTemplates.Create(SheetKind.Character, SheetTemplate.Blank);
        Assert.AreEqual(0, sheet.Resources.Count + sheet.Attributes.Count + sheet.Rolls.Count + sheet.Sections.Count);
    }

    [Test]
    public void Create_Creature_HasNoCharacterResources()
    {
        Assert.AreEqual(1, SheetTemplates.Create(SheetKind.Character, SheetTemplate.Dnd).Resources.Count);
        Assert.AreEqual(0, SheetTemplates.Create(SheetKind.Creature, SheetTemplate.Dnd).Resources.Count);
        Assert.AreEqual(3, SheetTemplates.Create(SheetKind.Character, SheetTemplate.Cthulhu).Resources.Count);
        Assert.AreEqual(0, SheetTemplates.Create(SheetKind.Creature, SheetTemplate.Cthulhu).Resources.Count);
    }

    [Test]
    public void Create_Twice_GivesDifferentIds() =>
        Assert.AreNotEqual(SheetTemplates.Create(SheetKind.Creature, SheetTemplate.Dnd).Id, SheetTemplates.Create(SheetKind.Creature, SheetTemplate.Dnd).Id);
}
