using System;
using System.Linq;
using NUnit.Framework;

public class SheetMergeTests
{
    CharacterSheet original;
    CharacterSheet edited;
    CharacterSheet current;

    [SetUp]
    public void SetUp()
    {
        original = SheetTemplates.Create(SheetKind.Character, SheetTemplate.Dnd);
        original.Resources.Add(new SheetResource { Name = "Magias", Current = 4, Max = 4 });
        edited = SheetSerializer.Copy(original);
        current = SheetSerializer.Copy(original);
    }

    [Test]
    public void Merge_NothingEdited_KeepsTheCurrentSheet()
    {
        current.Name = "Outro";
        current.Hp = 3;
        current.Rolls.RemoveAt(0);
        current.Version = 9;
        Assert.AreEqual(SheetSerializer.ToJson(current), SheetSerializer.ToJson(SheetMerge.Merge(original, edited, current)));
    }

    [Test]
    public void Merge_NothingElseChanged_GivesTheEditedSheet()
    {
        edited.Name = "Thorin";
        edited.Kind = SheetKind.Creature;
        edited.Adventure = "A Última Frota";
        edited.Status = SheetStatus.Retired;
        edited.Size = 2;
        edited.Speed = 6f;
        edited.MaxHp = 30;
        edited.Hp = 25;
        edited.Resources[0].Max = 5;
        edited.Attributes[1].Value = "18";
        edited.Rolls[1].Formula = "1d20+7";
        edited.Sections[0].Text = "Atletismo";
        edited.Sections.Add(new SheetSection { Title = "História" });
        Assert.AreEqual(SheetSerializer.ToJson(edited), SheetSerializer.ToJson(SheetMerge.Merge(original, edited, current)));
    }

    [Test]
    public void Merge_HpAndResourcesChangedByBoth_AddsTheDifference()
    {
        edited.Hp -= 2;
        edited.Resources[1].Current -= 1;
        current.Hp -= 3;
        current.Resources[1].Current -= 2;
        CharacterSheet merged = SheetMerge.Merge(original, edited, current);
        Assert.AreEqual(5, merged.Hp);
        Assert.AreEqual(1, merged.Resources[1].Current);
    }

    [Test]
    public void Merge_DifferentFields_KeepsBothChanges()
    {
        edited.Attributes[0].Value = "20";
        current.Attributes[2].Value = "8";
        current.Name = "Nome do mestre";
        CharacterSheet merged = SheetMerge.Merge(original, edited, current);
        Assert.AreEqual("20", merged.Attributes[0].Value);
        Assert.AreEqual("8", merged.Attributes[2].Value);
        Assert.AreEqual("Nome do mestre", merged.Name);
    }

    [Test]
    public void Merge_RowsAddedAndRemoved_KeepWhatTheOtherChanged()
    {
        edited.Resources.RemoveAt(0);
        edited.Resources.Add(new SheetResource { Name = "Flechas", Current = 20 });
        current.Resources[1].Current = 1;
        CharacterSheet merged = SheetMerge.Merge(original, edited, current);
        Assert.AreEqual("Magias,Flechas", string.Join(",", merged.Resources.Select(resource => resource.Name)));
        Assert.AreEqual(1, merged.Resources[0].Current);
    }

    [Test]
    public void Merge_RowAddedByTheOther_Stays()
    {
        edited.Resources[1].Current = 2;
        current.Resources.Insert(0, new SheetResource { Name = "Inspiração", Current = 1 });
        CharacterSheet merged = SheetMerge.Merge(original, edited, current);
        Assert.AreEqual(3, merged.Resources.Count);
        Assert.AreEqual(2, merged.Resources[2].Current);
    }

    [Test]
    public void Merge_RowsWithTheSameName_AreNotMixed()
    {
        foreach (CharacterSheet sheet in new[] { original, edited, current })
        {
            sheet.Rolls.Clear();
            sheet.Rolls.Add(new SheetRoll { Name = "Ataque", Formula = "1d20" });
            sheet.Rolls.Add(new SheetRoll { Name = "Ataque", Formula = "1d20+5" });
        }
        edited.Rolls[1].Formula = "1d20+6";
        CharacterSheet merged = SheetMerge.Merge(original, edited, current);
        Assert.AreEqual("1d20", merged.Rolls[0].Formula);
        Assert.AreEqual("1d20+6", merged.Rolls[1].Formula);
    }

    [Test]
    public void Merge_ValuesOutOfRange_AreCleaned()
    {
        edited.Hp = 0;
        current.Hp = 4;
        Assert.AreEqual(0, SheetMerge.Merge(original, edited, current).Hp);
    }

    [Test]
    public void Merge_IdentityAndDate_ComeFromTheCurrentSheet()
    {
        edited.Id = Guid.NewGuid().ToString();
        edited.Version = 99;
        edited.UpdatedAtUtc = DateTime.UtcNow;
        current.Version = 7;
        CharacterSheet merged = SheetMerge.Merge(original, edited, current);
        Assert.AreEqual(current.Id, merged.Id);
        Assert.AreEqual(7, merged.Version);
        Assert.AreEqual(current.UpdatedAtUtc, merged.UpdatedAtUtc);
    }
}
