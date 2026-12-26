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
        var map = new MapRecord { Name = "Floresta", ImageHash = "abc123", PixelsPerCell = 64f, OffsetX = 3f, TimeOfDay = 1, Walls = new byte[] { 1, 0, 4, 255 } };
        map.Tokens.Add(new TokenRecord { Name = "Ana", X = 1.5f, Z = -3f, Hp = 7, OwnerName = "Ana", MovedThisRound = 4.5f, Facing = 90f, VisionNear = 6f, VisionAngle = 360f });
        map.Tokens.Add(new TokenRecord { Name = "Goblin", Size = 1, Hidden = true });
        table.Maps.Add(map);
        table.ActiveMapId = map.Id;
        table.Initiative.Add(new InitiativeRecord { TokenId = map.Tokens[1].Id, Value = 17 });
        table.Initiative.Add(new InitiativeRecord { TokenId = map.Tokens[0].Id, Value = -2 });
        table.TurnId = map.Tokens[0].Id;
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
        StringAssert.Contains("\"format\": 2", TableSerializer.ToJson(SampleTable()));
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
    public void ToJson_FromJson_KeepsVisionWallsAndTime()
    {
        TableDocument table = TableSerializer.FromJson(TableSerializer.ToJson(SampleTable()));
        MapRecord map = table.Maps[0];
        TokenRecord ana = map.Tokens[0];
        TokenRecord goblin = map.Tokens[1];

        Assert.AreEqual(1, map.TimeOfDay);
        CollectionAssert.AreEqual(new byte[] { 1, 0, 4, 255 }, map.Walls);
        Assert.AreEqual(90f, ana.Facing);
        Assert.AreEqual(6f, ana.VisionNear);
        Assert.AreEqual(360f, ana.VisionAngle);
        Assert.AreEqual(TokenRecord.UseTableVision, ana.VisionRange);
        Assert.AreEqual(TokenRecord.UseTableVision, goblin.VisionNear);
    }

    [Test]
    public void FromJson_FileWithoutVision_OpensAtDayWithoutWallsAndTableVision()
    {
        TableDocument table = TableSerializer.FromJson("{\"format\": 1, \"maps\": [{\"tokens\": [{\"name\": \"Goblin\"}]}]}");
        TokenRecord token = table.Maps[0].Tokens[0];
        Assert.AreEqual(0, table.Maps[0].TimeOfDay);
        Assert.IsNull(table.Maps[0].Walls);
        Assert.AreEqual(0f, token.Facing);
        Assert.AreEqual(TokenRecord.UseTableVision, token.VisionNear);
        Assert.AreEqual(TokenRecord.UseTableVision, token.VisionAngle);
        Assert.AreEqual(TokenRecord.UseTableVision, token.VisionRange);
    }

    [Test]
    public void FromJson_FormatOne_MovesTimeToEveryScene()
    {
        TableDocument table = TableSerializer.FromJson("{\"format\": 1, \"timeOfDay\": 1, \"maps\": [{\"name\": \"Vila\"}, {\"name\": \"Cripta\"}]}");
        Assert.AreEqual(TableSerializer.CurrentFormat, table.Format);
        Assert.AreEqual(1, table.Maps[0].TimeOfDay);
        Assert.AreEqual(1, table.Maps[1].TimeOfDay);
    }

    [Test]
    public void ToJson_FromJson_KeepsScenesAndSpots()
    {
        TableDocument table = SampleTable();
        var crypt = new MapRecord { Name = "Cripta", ThumbHash = "def" };
        crypt.Spots.Add(new TokenSpot { Id = "ana", X = 3f, Z = -6f });
        table.Maps.Add(crypt);

        TableDocument loaded = TableSerializer.FromJson(TableSerializer.ToJson(table));
        Assert.AreEqual(2, loaded.Maps.Count);
        Assert.AreEqual(table.ActiveMapId, loaded.ActiveMapId);
        Assert.AreEqual("def", loaded.Maps[1].ThumbHash);
        Assert.AreEqual(-6f, loaded.Maps[1].Spots[0].Z);
    }

    [Test]
    public void FromJson_UnknownField_IsIgnored()
    {
        Assert.DoesNotThrow(() => TableSerializer.FromJson("{\"format\": 1, \"campoDoFuturo\": 123}"));
    }

    [Test]
    public void ToJson_FromJson_KeepsInitiative()
    {
        TableDocument table = SampleTable();
        TableDocument loaded = TableSerializer.FromJson(TableSerializer.ToJson(table));
        Assert.AreEqual(2, loaded.Initiative.Count);
        Assert.AreEqual(table.Maps[0].Tokens[1].Id, loaded.Initiative[0].TokenId);
        Assert.AreEqual(17, loaded.Initiative[0].Value);
        Assert.AreEqual(-2, loaded.Initiative[1].Value);
        Assert.AreEqual(table.TurnId, loaded.TurnId);
    }

    [Test]
    public void FromJson_FileWithoutInitiative_OpensWithEmptyOrder()
    {
        TableDocument table = TableSerializer.FromJson("{\"format\": 2, \"combatActive\": true, \"round\": 3}");
        Assert.AreEqual(0, table.Initiative.Count);
        Assert.AreEqual("", table.TurnId);
    }

    [Test]
    public void ToJson_FromJson_KeepsTokenSheet()
    {
        TableDocument table = SampleTable();
        CharacterSheet sheet = SheetTemplates.Create(SheetKind.Creature, SheetTemplate.Dnd);
        sheet.UpdatedAtUtc = new DateTime(2026, 12, 24, 22, 0, 0, DateTimeKind.Utc);
        table.Maps[0].Tokens[1].Sheet = sheet;

        TableDocument again = TableSerializer.FromJson(TableSerializer.ToJson(table));
        Assert.IsNull(again.Maps[0].Tokens[0].Sheet);
        Assert.AreEqual(SheetSerializer.ToJson(sheet), SheetSerializer.ToJson(again.Maps[0].Tokens[1].Sheet));
    }
}