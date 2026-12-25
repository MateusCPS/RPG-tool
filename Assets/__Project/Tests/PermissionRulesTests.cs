using NUnit.Framework;

public class PermissionRulesTests
{
    const string Ana = "player-ana";
    const string Bruno = "player-bruno";

    [Test]
    public void CanMoveToken_MasterOnAnyToken_ReturnsTrue()
    {
        Assert.IsTrue(PermissionRules.CanMoveToken(TableRole.Master, Ana, Bruno));
    }
    
    [Test]
    public void CanManageTokens_Master_ReturnsTrue()
    {
        Assert.IsTrue(PermissionRules.CanManageTokens(TableRole.Master));
    }

    [Test]
    public void CanSeeHiddenTokens_Master_ReturnsTrue()
    {
        Assert.IsTrue(PermissionRules.CanSeeHiddenTokens(TableRole.Master));
    }

    [Test]
    public void CanMoveToken_PlayerOnOwnToken_ReturnsTrue()
    {
        Assert.IsTrue(PermissionRules.CanMoveToken(TableRole.Player, Ana, Ana));
    }

    [Test]
    public void CanChangeHp_PlayerOnOwnToken_ReturnsTrue()
    {
        Assert.IsTrue(PermissionRules.CanChangeHp(TableRole.Player, Ana, Ana));
    } 

    [Test]
    public void CanMoveToken_PlayerOnOtherPlayersToken_ReturnsFalse()
    {
        Assert.IsFalse(PermissionRules.CanMoveToken(TableRole.Player, Ana, Bruno));
    }

    [Test]
    public void CanChangeHp_PlayerOnOtherPlayersToken_ReturnsFalse()
    {
        Assert.IsFalse(PermissionRules.CanChangeHp(TableRole.Player, Ana, Bruno));
    } 

    [Test]
    public void CanMoveToken_PlayerOnUnownedToken_ReturnsFalse()
    {
        Assert.IsFalse(PermissionRules.CanMoveToken(TableRole.Player, Ana, ""));
    }

    [Test]
    public void CanManageTokens_Player_ReturnsFalse()
    {
        Assert.IsFalse(PermissionRules.CanManageTokens(TableRole.Player));
    }

    [Test]
    public void CanSeeHiddenTokens_Player_ReturnsFalse()
    {
        Assert.IsFalse(PermissionRules.CanSeeHiddenTokens(TableRole.Player));
    }

    [Test]
    public void CanMoveToken_SpectatorOnOwnToken_ReturnsFalse()
    {
        Assert.IsFalse(PermissionRules.CanMoveToken(TableRole.Spectator, Ana, Ana));
    }

    [Test]
    public void CanMoveToken_EmptyRequesterOnUnownedToken_ReturnsFalse()
    {
        Assert.IsFalse(PermissionRules.CanMoveToken(TableRole.Player, "", ""));
    }

    [Test]
    public void CanSeeToken_PlayerVisibleToken_ReturnsTrue()
    {
        Assert.IsTrue(PermissionRules.CanSeeToken(TableRole.Player, false));
    }

    [Test]
    public void CanSeeToken_PlayerHiddenToken_ReturnsFalse()
    {
        Assert.IsFalse(PermissionRules.CanSeeToken(TableRole.Player, true));
    }

    [Test]
    public void CanSeeToken_MasterHiddenToken_ReturnsTrue()
    {
        Assert.IsTrue(PermissionRules.CanSeeToken(TableRole.Master, true));
    }

    [Test]
    public void CanRollDice_Player_ReturnsTrue()
    {
        Assert.IsTrue(PermissionRules.CanRollDice(TableRole.Player));
    }

    [Test]
    public void CanRollDice_Spectator_ReturnsFalse()
    {
        Assert.IsFalse(PermissionRules.CanRollDice(TableRole.Spectator));
    }

    [Test]
    public void CanRollInSecret_OnlyMaster_ReturnsTrue()
    {
        Assert.IsTrue(PermissionRules.CanRollInSecret(TableRole.Master));
        Assert.IsFalse(PermissionRules.CanRollInSecret(TableRole.Player));
    }

    [TestCase(false, true, false, true)]
    [TestCase(false, false, true, true)]
    [TestCase(false, false, false, false)]
    [TestCase(true, true, true, false)]
    public void CanSeeInitiative_Player_SeesPartyAndWhatWasSeen(bool hidden, bool hasOwner, bool seen, bool expected)
    {
        Assert.AreEqual(expected, PermissionRules.CanSeeInitiative(TableRole.Player, hidden, hasOwner, seen));
    }

    [Test]
    public void CanSeeInitiative_Master_SeesEverything()
    {
        Assert.IsTrue(PermissionRules.CanSeeInitiative(TableRole.Master, true, false, false));
    }

    [TestCase(Ana, false, true, true)]
    [TestCase(Bruno, false, true, false)]
    [TestCase("", false, true, false)]
    [TestCase(Ana, true, true, false)]
    [TestCase(Ana, false, false, false)]
    public void CanUseSheet_Player_OnlyTheOwnVisibleCharacter(string owner, bool hidden, bool isCharacter, bool expected)
    {
        Assert.AreEqual(expected, PermissionRules.CanUseSheet(TableRole.Player, Ana, owner, hidden, isCharacter));
    }

    [Test]
    public void CanUseSheet_Master_UsesEverySheet()
    {
        Assert.IsTrue(PermissionRules.CanUseSheet(TableRole.Master, Ana, "", true, false));
    }

    [Test]
    public void CanUseSheet_SpectatorOnOwnToken_ReturnsFalse()
    {
        Assert.IsFalse(PermissionRules.CanUseSheet(TableRole.Spectator, Ana, Ana, false, true));
    }
}
