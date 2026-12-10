using System;
using NUnit.Framework;

public class TableSerializerTests
{
    static TableDocument SampleTable()
    {
        var table = new TableDocument
        {
            Name = "Acampamento",
            Version = 3,
            UpdatedAtUtc = new DateTime(2026, 12, 8, 13, 0, 0, DateTimeKind.Utc),
            MovementMode = 1,
            CombatActive = true,
            Round = 2,
        };
        var map = new MapRecord { Name = "Floresta", ImageHash = "abc123", PixelsPerCell = 64f, OffsetX = 3f };
        map.Tokens.Add(new TokenRecord { Name = "Ana", X = 1.5f, Z = -3f, Hp = 7, OwnerName = "Ana", MovedThisRound = 4.5f });
        map.Tokens.Add(new TokenRecord { Name = "Goblin", Size = 1, Hidden = true });
        table.Maps.Add(map);
        table.ActiveMapId = map.Id;
        return table;
    }

    [Test]
    public void ToJson_FromJson_RoundTrip_KeepsEverything()
    {
        string json = TableSerializer.ToJson(SampleTable());
        string again = TableSerializer.ToJson(TableSerializer.FromJson(json));
        Assert.AreEqual(json, again);
    }

    [Test]
    public void ToJson_WritesCurrentFormatInCamelCase()
    {
        StringAssert.Contains("\"format\": 1", TableSerializer.ToJson(SampleTable()));
    }

    [Test]
    public void FromJson_NewerFormat_ThrowsTooNew()
    {
        var error = Assert.Throws<SaveTooNewException>(() => TableSerializer.FromJson("{\"format\": 99}"));
        Assert.AreEqual(99, error.Format);
    }

    [Test]
    public void FromJson_InvalidJson_ThrowsCorrupt()
    {
        Assert.Throws<SaveCorruptException>(() => TableSerializer.FromJson("{ isso não é json"));
    }

    [Test]
    public void FromJson_MissingFormat_ThrowsCorrupt()
    {
        Assert.Throws<SaveCorruptException>(() => TableSerializer.FromJson("{\"name\": \"Mesa\"}"));
    }

    [Test]
    public void FromJson_MissingFields_UsesDefaults()
    {
        TableDocument table = TableSerializer.FromJson("{\"format\": 1, \"maps\": [{\"tokens\": [{\"name\": \"Goblin\"}]}]}");
        TokenRecord token = table.Maps[0].Tokens[0];
        Assert.AreEqual("Goblin", token.Name);
        Assert.AreEqual(1, token.Size);
        Assert.AreEqual(10, token.Hp);
        Assert.AreEqual(9f, token.Speed);
    }

    [Test]
    public void FromJson_UnknownField_IsIgnored()
    {
        Assert.DoesNotThrow(() => TableSerializer.FromJson("{\"format\": 1, \"campoDoFuturo\": 123}"));
    }
}