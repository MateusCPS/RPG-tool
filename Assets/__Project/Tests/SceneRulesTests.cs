using System.Collections.Generic;
using NUnit.Framework;

public class SceneRulesTests
{
    static TableDocument Table(out MapRecord village, out MapRecord crypt)
    {
        village = new MapRecord { Name = "Vila" };
        crypt = new MapRecord { Name = "Cripta" };
        var table = new TableDocument { ActiveMapId = village.Id };
        table.Maps.Add(village);
        table.Maps.Add(crypt);
        return table;
    }

    static TokenRecord Token(string id, float x, float z, string owner = "", int size = 1) =>
        new TokenRecord { Id = id, X = x, Z = z, OwnerName = owner, Size = size, MovedThisRound = 6f };

    static bool HasOwner(TokenRecord token) => token.OwnerName.Length > 0;

    [Test]
    public void Active_UnknownId_FallsBackToFirstScene()
    {
        TableDocument table = Table(out MapRecord village, out _);
        table.ActiveMapId = "sumiu";
        Assert.AreSame(village, SceneRules.Active(table));
    }

    [Test]
    public void EnsureActive_EmptyTable_CreatesFirstScene()
    {
        var table = new TableDocument();
        MapRecord scene = SceneRules.EnsureActive(table);
        Assert.AreEqual(1, table.Maps.Count);
        Assert.AreEqual(scene.Id, table.ActiveMapId);
        Assert.IsTrue(scene.InPlay);
        Assert.AreSame(scene, SceneRules.EnsureActive(table));
        Assert.AreEqual(1, table.Maps.Count);
    }

    [Test]
    public void Remove_ActiveScene_IsRefused()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        Assert.IsFalse(SceneRules.Remove(table, village.Id));
        Assert.IsFalse(SceneRules.Remove(table, "sumiu"));
        Assert.IsTrue(SceneRules.Remove(table, crypt.Id));
        Assert.AreEqual(1, table.Maps.Count);
    }

    [Test]
    public void CleanName_EmptyOrLong_IsFixed()
    {
        TableDocument table = Table(out _, out _);
        Assert.AreEqual("Cena 3", SceneRules.CleanName(table, "  "));
        Assert.AreEqual("Cripta", SceneRules.CleanName(table, " Cripta "));
        Assert.AreEqual(TableLibrary.MaxNameLength, SceneRules.CleanName(table, new string('a', 200)).Length);
    }

    [Test]
    public void MoveTokens_TakesOnlyTravellers()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        village.Tokens.Add(Token("ana", 3f, 3f, "Ana"));
        village.Tokens.Add(Token("goblin", 9f, 9f));
        crypt.Tokens.Add(Token("esqueleto", 1f, 1f));

        SceneRules.MoveTokens(table, crypt, HasOwner);

        Assert.AreEqual(1, village.Tokens.Count);
        Assert.AreEqual("goblin", village.Tokens[0].Id);
        Assert.AreEqual(9f, village.Tokens[0].X);
        Assert.AreEqual(2, crypt.Tokens.Count);
        Assert.AreEqual("ana", crypt.Tokens[1].Id);
    }

    [Test]
    public void MoveTokens_ReturningToken_GoesBackToWhereItWas()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        TokenRecord ana = Token("ana", 12f, -4.5f, "Ana");
        village.Tokens.Add(ana);

        SceneRules.MoveTokens(table, crypt, HasOwner);
        ana.X = 30f;
        ana.Z = 40f;
        SceneRules.MoveTokens(table, village, HasOwner);

        Assert.AreEqual(12f, ana.X);
        Assert.AreEqual(-4.5f, ana.Z);
        Assert.AreEqual(0, village.Spots.Count);

        SceneRules.MoveTokens(table, crypt, HasOwner);
        Assert.AreEqual(30f, ana.X);
        Assert.AreEqual(40f, ana.Z);
        Assert.AreEqual(1, village.Spots.Count);
    }

    [Test]
    public void MoveTokens_LastTaken_HasTheHighestArrival()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        TokenRecord ana = Token("ana", 3f, 3f, "Ana");
        TokenRecord wolf = Token("lobo", 6f, 6f, "Ana");
        village.Tokens.Add(ana);
        village.Tokens.Add(wolf);
        crypt.Tokens.Add(Token("esqueleto", 1f, 1f));

        SceneRules.MoveTokens(table, crypt, token => token.Id == "ana");
        Assert.Greater(ana.Arrival, 0);
        Assert.AreEqual(0, wolf.Arrival);
        Assert.AreEqual(0, crypt.Tokens[0].Arrival);

        SceneRules.MoveTokens(table, crypt, token => token.Id == "lobo");
        Assert.Greater(wolf.Arrival, ana.Arrival);

        SceneRules.MoveTokens(table, village, HasOwner);
        Assert.AreEqual(ana.Arrival, wolf.Arrival);
        Assert.AreEqual(0, crypt.Tokens[0].Arrival);
    }

    [Test]
    public void GiveSpots_WithoutSpot_GetsOneNearTheMiddleAndKeepsFacing()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        village.Tokens.Add(Token("ana", 30f, 30f, "Ana"));
        village.Tokens[0].Facing = 90f;
        village.Tokens.Add(Token("goblin", 9f, 9f));

        SceneRules.GiveSpots(table, crypt, HasOwner);

        Assert.AreEqual(1, crypt.Spots.Count);
        Assert.AreEqual("ana", crypt.Spots[0].Id);
        Assert.Less(System.Math.Abs(crypt.Spots[0].X), 1.5f);
        Assert.AreEqual(90f, crypt.Spots[0].Facing);
        Assert.AreEqual(2, village.Tokens.Count);
        Assert.AreEqual(0, crypt.Tokens.Count);
    }

    [Test]
    public void GiveSpots_PlacedByTheMaster_StaysWhereItWasLeft()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        village.Tokens.Add(Token("ana", 0f, 0f, "Ana"));
        SceneRules.SetSpot(crypt, "ana", 12f, -6f, 180f);

        SceneRules.GiveSpots(table, crypt, HasOwner);

        Assert.AreEqual(1, crypt.Spots.Count);
        Assert.AreEqual(12f, crypt.Spots[0].X);
        Assert.AreEqual(-6f, crypt.Spots[0].Z);
        Assert.AreEqual(180f, crypt.Spots[0].Facing);
    }

    [Test]
    public void GiveSpots_SavedBeforeFacingExisted_UsesTheTokenFacing()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        village.Tokens.Add(Token("ana", 0f, 0f, "Ana"));
        village.Tokens[0].Facing = 45f;
        crypt.Spots.Add(new TokenSpot { Id = "ana", X = 3f, Z = 3f });

        SceneRules.GiveSpots(table, crypt, HasOwner);

        Assert.AreEqual(45f, crypt.Spots[0].Facing);
        Assert.AreEqual(3f, crypt.Spots[0].X);
    }

    [TestCase(1)]
    [TestCase(3)]
    public void GiveSpots_SceneWithTokens_NobodyLandsOnThem(int size)
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        for (int i = 0; i < 6; i++) village.Tokens.Add(Token("jogador" + i, 0f, 0f, "Ana", size));
        for (int i = -2; i <= 2; i++) crypt.Tokens.Add(Token("monstro" + i, i * 3f + 0.75f, 0.75f));

        SceneRules.GiveSpots(table, crypt, HasOwner);

        Assert.AreEqual(6, crypt.Spots.Count);
        float reach = (size + 1) * 0.5f * crypt.CellSize;
        foreach (TokenSpot spot in crypt.Spots)
            foreach (TokenRecord monster in crypt.Tokens)
                Assert.IsFalse(System.Math.Abs(spot.X - monster.X) < reach && System.Math.Abs(spot.Z - monster.Z) < reach, spot.Id + " caiu em " + monster.Id);
    }

    [Test]
    public void MoveTokens_WithMark_ArrivesOnItLookingWhereItLooks()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        TokenRecord ana = Token("ana", 0f, 0f, "Ana");
        village.Tokens.Add(ana);
        SceneRules.SetSpot(crypt, "ana", 12f, -6f, 270f);

        SceneRules.MoveTokens(table, crypt, HasOwner);

        Assert.AreEqual(12f, ana.X);
        Assert.AreEqual(-6f, ana.Z);
        Assert.AreEqual(270f, ana.Facing);
        Assert.AreEqual(0, crypt.Spots.Count);
    }

    [Test]
    public void MoveTokens_MovementOfTheRound_StaysOnlyWithTravellers()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        TokenRecord ana = Token("ana", 0f, 0f, "Ana");
        TokenRecord goblin = Token("goblin", 0f, 0f);
        village.Tokens.Add(ana);
        village.Tokens.Add(goblin);

        SceneRules.MoveTokens(table, crypt, HasOwner);
        Assert.AreEqual(6f, goblin.MovedThisRound);
        SceneRules.Retire(village);

        Assert.AreEqual(6f, ana.MovedThisRound);
        Assert.AreEqual(0f, goblin.MovedThisRound);
        Assert.IsFalse(village.InPlay);
    }

    [Test]
    public void MoveTokens_SplitGroup_ComesFromEverySceneWithoutOverlap()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        var tower = new MapRecord { Name = "Torre" };
        table.Maps.Add(tower);
        for (int i = 0; i < 3; i++) village.Tokens.Add(Token("vila" + i, i, 0f, "Ana", 2));
        for (int i = 0; i < 3; i++) crypt.Tokens.Add(Token("cripta" + i, i, 0f, "Bia"));

        SceneRules.MoveTokens(table, tower, HasOwner);

        Assert.AreEqual(6, tower.Tokens.Count);
        Assert.AreEqual(0, village.Tokens.Count + crypt.Tokens.Count);
        Assert.AreEqual(3, village.Spots.Count);
        Assert.AreEqual(3, crypt.Spots.Count);
        for (int i = 0; i < 6; i++)
            for (int j = i + 1; j < 6; j++)
            {
                TokenRecord a = tower.Tokens[i];
                TokenRecord b = tower.Tokens[j];
                float reach = (a.Size + b.Size) * 0.5f * tower.CellSize - 0.01f;
                Assert.IsFalse(System.Math.Abs(a.X - b.X) < reach && System.Math.Abs(a.Z - b.Z) < reach, a.Id + " em cima de " + b.Id);
            }
    }

    [Test]
    public void MoveTokens_OnlyChosen_LeavesTheOthers()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        village.Tokens.Add(Token("ana", 0f, 0f, "Ana"));
        village.Tokens.Add(Token("bia", 3f, 0f, "Bia"));
        village.Tokens.Add(Token("cavalo", 6f, 0f));

        SceneRules.MoveTokens(table, crypt, token => token.Id == "ana" || token.Id == "cavalo");

        Assert.AreEqual(1, village.Tokens.Count);
        Assert.AreEqual("bia", village.Tokens[0].Id);
        Assert.AreEqual(2, crypt.Tokens.Count);
    }

    [Test]
    public void MoveTokens_AlreadyInTheScene_StaysWithoutASpot()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        village.Tokens.Add(Token("ana", 0f, 0f, "Ana"));
        crypt.Tokens.Add(Token("bia", 7f, 7f, "Bia"));

        SceneRules.MoveTokens(table, crypt, HasOwner);

        Assert.AreEqual(2, crypt.Tokens.Count);
        Assert.AreEqual(7f, crypt.Tokens[0].X);
        Assert.AreEqual(0, crypt.Spots.Count);
    }

    [Test]
    public void Remove_SceneInPlay_IsRefused()
    {
        TableDocument table = Table(out _, out MapRecord crypt);
        crypt.InPlay = true;
        Assert.IsFalse(SceneRules.Remove(table, crypt.Id));
        SceneRules.Retire(crypt);
        Assert.IsTrue(SceneRules.Remove(table, crypt.Id));
    }


    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void ArrivalPoint_NeverRepeatsASquare(int size)
    {
        const float Cell = 1.5f;
        var used = new HashSet<string>();
        for (int i = 0; i < 30; i++)
        {
            SceneRules.ArrivalPoint(i, Cell, size, out float x, out float z);
            string square = System.Math.Floor(x / (Cell * size)) + ":" + System.Math.Floor(z / (Cell * size));
            Assert.IsTrue(used.Add(square), $"Ponto {i} repetiu o quadrado {square}.");
        }
    }

    [Test]
    public void ArrivalPoint_StaysNearTheMiddle()
    {
        SceneRules.ArrivalPoint(0, 1.5f, 1, out float x, out float z);
        Assert.Less(System.Math.Abs(x) + System.Math.Abs(z), 1.5f);
        SceneRules.ArrivalPoint(8, 1.5f, 1, out x, out z);
        Assert.Less(System.Math.Max(System.Math.Abs(x), System.Math.Abs(z)), 3f);
    }

    [Test]
    public void UsedAssets_KeepsOnlyWhatSomeSceneUses()
    {
        TableDocument table = Table(out MapRecord village, out MapRecord crypt);
        village.ImageHash = "vila";
        crypt.ImageHash = "cripta";
        crypt.ThumbHash = "mini";
        crypt.Tokens.Add(new TokenRecord { ImageHash = "goblin" });
        var all = new Dictionary<string, byte[]>
        {
            { "vila", new byte[1] }, { "cripta", new byte[1] }, { "mini", new byte[1] }, { "goblin", new byte[1] }, { "velha", new byte[1] }
        };

        Dictionary<string, byte[]> used = SceneRules.UsedAssets(table, all);

        CollectionAssert.AreEquivalent(new[] { "vila", "cripta", "mini", "goblin" }, used.Keys);
    }
}
