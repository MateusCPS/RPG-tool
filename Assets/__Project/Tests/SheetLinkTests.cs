using System;
using NUnit.Framework;

public class SheetLinkTests
{
    const string Token = "token-1";

    CharacterSheet table;
    CharacterSheet local;

    [SetUp]
    public void SetUp()
    {
        table = SheetTemplates.Create(SheetKind.Character, SheetTemplate.Dnd);
        table.Version = 5;
        table.UpdatedAtUtc = new DateTime(2026, 12, 24, 20, 0, 0, DateTimeKind.Utc);
        local = SheetLink.Follow(table, Token);
    }

    static void Change(CharacterSheet sheet, int minutesLater)
    {
        sheet.Version += 1;
        sheet.UpdatedAtUtc = sheet.UpdatedAtUtc.AddMinutes(minutesLater);
    }

    [Test]
    public void Follow_TableSheet_RemembersTheTokenAndLeavesTheTableAlone()
    {
        Assert.AreEqual(Token, local.SyncedToken);
        Assert.AreEqual(5, local.SyncedVersion);
        Assert.AreEqual("", table.SyncedToken);
        Assert.IsTrue(SheetLink.IsFollowing(local, table, Token));
    }

    [Test]
    public void CanFollow_TableChanged_ReturnsTrue()
    {
        Change(table, 1);
        Assert.IsFalse(SheetLink.IsFollowing(local, table, Token));
        Assert.IsTrue(SheetLink.CanFollow(local, table, Token));
    }

    [Test]
    public void CanFollow_ChangedAtHome_ReturnsFalse()
    {
        Change(local, 1);
        Assert.IsFalse(SheetLink.CanFollow(local, table, Token));
        Change(table, 2);
        Assert.IsFalse(SheetLink.CanFollow(local, table, Token));
    }

    [Test]
    public void CanFollow_OlderSaveOnTheTable_ReturnsFalse()
    {
        table.Version = 3;
        Assert.IsFalse(SheetLink.CanFollow(local, table, Token));
    }

    [Test]
    public void CanFollow_AnotherToken_ReturnsFalse()
    {
        Change(table, 1);
        Assert.IsFalse(SheetLink.CanFollow(local, table, "token-2"));
    }

    [Test]
    public void CanFollow_SheetJustAccepted_ReturnsTrue()
    {
        CharacterSheet neverLinked = SheetLink.Unlinked(table);
        Assert.IsFalse(SheetLink.IsFollowing(neverLinked, table, Token));
        Assert.IsTrue(SheetLink.CanFollow(neverLinked, table, Token));
    }

    [Test]
    public void CanFollow_SameVersionFromAnotherDay_ReturnsFalse()
    {
        CharacterSheet neverLinked = SheetLink.Unlinked(table);
        neverLinked.UpdatedAtUtc = neverLinked.UpdatedAtUtc.AddDays(-1);
        Assert.IsFalse(SheetLink.CanFollow(neverLinked, table, Token));
    }

    [Test]
    public void Unlinked_LinkedSheet_ForgetsTheTokenAndKeepsTheRest()
    {
        CharacterSheet copy = SheetLink.Unlinked(local);
        Assert.AreEqual(SheetSerializer.ToJson(table), SheetSerializer.ToJson(copy));
        Assert.AreEqual(Token, local.SyncedToken);
    }
}
