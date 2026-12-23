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
            TimeOfDay = 1,
        };
        var map = new MapRecord { Name = "Floresta", ImageHash = "abc123", PixelsPerCell = 64f, OffsetX = 3f, Walls = new byte[] { 1, 0, 4, 255 } };
        map.Tokens.Add(new TokenRecord { Name = "Ana", X = 1.5f, Z = -3f, Hp = 7, OwnerName = "Ana", MovedThisRound = 4.5f, Facing = 90f, VisionNear = 6f, VisionAngle = 360f });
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
    public void ToJson_FromJson_KeepsVisionWallsAndTime()
    {
        TableDocument table = TableSerializer.FromJson(TableSerializer.ToJson(SampleTable()));
        MapRecord map = table.Maps[0];
        TokenRecord ana = map.Tokens[0];
        TokenRecord goblin = map.Tokens[1];

        Assert.AreEqual(1, table.TimeOfDay);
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
        Assert.AreEqual(0, table.TimeOfDay);
        Assert.IsNull(table.Maps[0].Walls);
        Assert.AreEqual(0f, token.Facing);
        Assert.AreEqual(TokenRecord.UseTableVision, token.VisionNear);
        Assert.AreEqual(TokenRecord.UseTableVision, token.VisionAngle);
        Assert.AreEqual(TokenRecord.UseTableVision, token.VisionRange);
    }

    [Test]
    public void FromJson_UnknownField_IsIgnored()
    {
        Assert.DoesNotThrow(() => TableSerializer.FromJson("{\"format\": 1, \"campoDoFuturo\": 123}"));
    }
}