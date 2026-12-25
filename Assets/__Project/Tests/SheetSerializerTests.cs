using System;
using NUnit.Framework;

public class SheetSerializerTests
{
    static CharacterSheet SampleSheet()
    {
        var sheet = new CharacterSheet
        {
            Name = "Thorin",
            Adventure = "A Última Frota",
            Version = 4,
            UpdatedAtUtc = new DateTime(2026, 12, 24, 22, 0, 0, DateTimeKind.Utc),
            Kind = SheetKind.Creature,
            Status = SheetStatus.Fallen,
            Size = 2,
            Speed = 7.5f,
            Hp = 18,
            MaxHp = 24
        };
        sheet.Resources.Add(new SheetResource { Name = "Magia nível 1", Current = 3, Max = 4 });
        sheet.Attributes.Add(new SheetAttribute { Name = "Força", Value = "16 (+3)" });
        sheet.Rolls.Add(new SheetRoll { Name = "Machado", Formula = "1d20+5" });
        sheet.Sections.Add(new SheetSection { Title = "Equipamento", Text = "Corda\nTocha" });
        return sheet;
    }

    [Test]
    public void ToJson_FromJson_RoundTrip_KeepsEverything()
    {
        string json = SheetSerializer.ToJson(SampleSheet());
        Assert.AreEqual(json, SheetSerializer.ToJson(SheetSerializer.FromJson(json)));
    }

    [Test]
    public void ToJson_WritesFormatAndNumericKind()
    {
        string json = SheetSerializer.ToJson(SampleSheet());
        StringAssert.Contains("\"format\": 1", json);
        StringAssert.Contains("\"kind\": 1", json);
        StringAssert.Contains("\"status\": 2", json);
    }

    [Test]
    public void FromJson_OnlyFormat_FillsDefaults()
    {
        CharacterSheet sheet = SheetSerializer.FromJson("{\"format\": 1}");
        Assert.AreEqual("Sem nome", sheet.Name);
        Assert.AreEqual(10, sheet.MaxHp);
    }

    [Test]
    public void FromJson_ValuesOutOfRange_AreCleaned()
    {
        CharacterSheet sheet = SheetSerializer.FromJson("{\"format\": 1, \"size\": 50, \"hp\": -3, \"rolls\": null}");
        Assert.AreEqual(SheetRules.MaxSize, sheet.Size);
        Assert.AreEqual(0, sheet.Hp);
        Assert.AreEqual(0, sheet.Rolls.Count);
    }

    [Test]
    public void FromJson_NewerFormat_ThrowsTooNewAboutTheSheet()
    {
        var error = Assert.Throws<SaveTooNewException>(() => SheetSerializer.FromJson("{\"format\": 99}"));
        StringAssert.StartsWith("Esta ficha", error.Message);
    }

    [TestCase("isto não é json")]
    [TestCase("[]")]
    [TestCase("{}")]
    [TestCase("{\"format\": 99999999999}")]
    [TestCase("{\"format\": 1, \"hp\": 99999999999}")]
    [TestCase("{\"format\": 1, \"hp\": \"muita\"}")]
    [TestCase("{\"format\": 1, \"resources\": 5}")]
    public void FromJson_BadFile_ThrowsCorrupt(string json) =>
        Assert.Throws<SaveCorruptException>(() => SheetSerializer.FromJson(json));

    [Test]
    public void Copy_ChangingTheCopy_DoesNotTouchTheOriginal()
    {
        CharacterSheet original = SheetTemplates.Create(SheetKind.Character, SheetTemplate.Dnd);
        CharacterSheet copy = SheetSerializer.Copy(original);
        Assert.AreEqual(SheetSerializer.ToJson(original), SheetSerializer.ToJson(copy));
        copy.Resources[0].Current = 0;
        copy.Attributes.RemoveAt(0);
        Assert.AreEqual(1, original.Resources[0].Current);
        Assert.AreEqual("Força", original.Attributes[0].Name);
    }
}
