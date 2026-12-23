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
    public void MoveGroup_TakesOnlyTravellers()
    {
        Table(out MapRecord village, out MapRecord crypt);
        village.Tokens.Add(Token("ana", 3f, 3f, "Ana"));
        village.Tokens.Add(Token("goblin", 9f, 9f));
        crypt.Tokens.Add(Token("esqueleto", 1f, 1f));

        SceneRules.MoveGroup(village, crypt, HasOwner);

        Assert.AreEqual(1, village.Tokens.Count);
        Assert.AreEqual("goblin", village.Tokens[0].Id);
        Assert.AreEqual(9f, village.Tokens[0].X);
        Assert.AreEqual(2, crypt.Tokens.Count);
        Assert.AreEqual("ana", crypt.Tokens[1].Id);
    }

    [Test]
    public void MoveGroup_ReturningToken_GoesBackToWhereItWas()
    {
        Table(out MapRecord village, out MapRecord crypt);
        TokenRecord ana = Token("ana", 12f, -4.5f, "Ana");
        village.Tokens.Add(ana);

        SceneRules.MoveGroup(village, crypt, HasOwner);
        ana.X = 30f;
        ana.Z = 40f;
        SceneRules.MoveGroup(crypt, village, HasOwner);

        Assert.AreEqual(12f, ana.X);
        Assert.AreEqual(-4.5f, ana.Z);
        Assert.AreEqual(0, village.Spots.Count);

        SceneRules.MoveGroup(village, crypt, HasOwner);
        Assert.AreEqual(30f, ana.X);
        Assert.AreEqual(40f, ana.Z);
        Assert.AreEqual(1, village.Spots.Count);
    }

    [Test]
    public void MoveGroup_MovementOfTheRound_StaysOnlyWithTravellers()
    {
        Table(out MapRecord village, out MapRecord crypt);
        TokenRecord ana = Token("ana", 0f, 0f, "Ana");
        TokenRecord goblin = Token("goblin", 0f, 0f);
        village.Tokens.Add(ana);
        village.Tokens.Add(goblin);

        SceneRules.MoveGroup(village, crypt, HasOwner);

        Assert.AreEqual(6f, ana.MovedThisRound);
        Assert.AreEqual(0f, goblin.MovedThisRound);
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
