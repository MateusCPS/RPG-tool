using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;

public class TableLibraryTests
{
    static readonly Dictionary<string, byte[]> NoAssets = new Dictionary<string, byte[]>();

    string folder;
    TableLibrary library;

    [SetUp]
    public void SetUp()
    {
        folder = Path.Combine(Path.GetTempPath(), "mesas-tests-" + Guid.NewGuid().ToString("N"));
        library = new TableLibrary(folder);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(folder, true);

    void WriteRaw(TableDocument table) =>
        File.WriteAllBytes(library.PathOf(table.Id), MesaArchive.Write(table, NoAssets));

    [Test]
    public void Create_NewTable_AppearsInListWithName()
    {
        TableDocument table = library.Create("A Última Frota");
        List<TableEntry> entries = library.List();
        Assert.AreEqual(1, entries.Count);
        Assert.AreEqual(table.Id, entries[0].Id);
        Assert.AreEqual("A Última Frota", entries[0].Name);
        Assert.IsTrue(entries[0].CanOpen);
    }

    [Test]
    public void List_TwoTables_MostRecentFirst()
    {
        WriteRaw(new TableDocument { Name = "Antiga", UpdatedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        WriteRaw(new TableDocument { Name = "Recente", UpdatedAtUtc = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc) });
        List<TableEntry> entries = library.List();
        Assert.AreEqual("Recente", entries[0].Name);
        Assert.AreEqual("Antiga", entries[1].Name);
    }

    [Test]
    public void List_AfterSavingTwice_IgnoresBackupFile()
    {
        TableDocument table = library.Create("Mesa");
        library.Save(table, NoAssets, null);
        Assert.IsTrue(File.Exists(SafeFile.BackupPath(library.PathOf(table.Id))));
        Assert.AreEqual(1, library.List().Count);
    }

    [Test]
    public void List_DamagedFile_ShowsProblemAndCannotOpen()
    {
        File.WriteAllBytes(library.PathOf(Guid.NewGuid().ToString()), Encoding.UTF8.GetBytes("não sou um zip"));
        TableEntry entry = library.List()[0];
        Assert.IsFalse(entry.CanOpen);
    }

    [Test]
    public void Rename_ExistingTable_ChangesNameAndKeepsId()
    {
        TableDocument table = library.Create("Rascunho");
        library.Rename(table.Id, "Hospital de Paracambi");
        TableEntry entry = library.List()[0];
        Assert.AreEqual(table.Id, entry.Id);
        Assert.AreEqual("Hospital de Paracambi", entry.Name);
    }

    [Test]
    public void Save_WithThumbnail_KeepsItAfterRename()
    {
        TableDocument table = library.Create("Mesa");
        var thumbnail = new byte[] { 9, 8, 7 };
        library.Save(table, NoAssets, thumbnail);
        library.Rename(table.Id, "Outro nome");
        CollectionAssert.AreEqual(thumbnail, library.List()[0].Thumbnail);
    }

    [Test]
    public void Duplicate_ExistingTable_NewIdSameMapsAndAssets()
    {
        TableDocument table = library.Create("Original");
        table.Maps.Add(new MapRecord { Name = "Acampamento", ImageHash = "abc" });
        var assets = new Dictionary<string, byte[]> { { "abc", new byte[] { 1, 2, 3 } } };
        library.Save(table, assets, null);

        TableDocument copy = library.Duplicate(table.Id, "Cópia");
        MesaContents loaded = library.Load(copy.Id);

        Assert.AreNotEqual(table.Id, copy.Id);
        Assert.AreEqual("Cópia", loaded.Table.Name);
        Assert.AreEqual("Acampamento", loaded.Table.Maps[0].Name);
        CollectionAssert.AreEqual(assets["abc"], loaded.Assets["abc"]);
        Assert.AreEqual(2, library.List().Count);
    }

    [Test]
    public void Delete_SavedTwice_RemovesFileAndBackup()
    {
        TableDocument table = library.Create("Mesa");
        library.Save(table, NoAssets, null);
        library.Delete(table.Id);
        Assert.IsFalse(File.Exists(library.PathOf(table.Id)));
        Assert.IsFalse(File.Exists(SafeFile.BackupPath(library.PathOf(table.Id))));
        Assert.AreEqual(0, library.List().Count);
    }

    [Test]
    public void Import_SameFileTwice_KeepsBothTables()
    {
        byte[] file = MesaArchive.Write(new TableDocument { Name = "Compartilhada" }, NoAssets);
        TableDocument first = library.Import(file);
        TableDocument second = library.Import(file);
        Assert.AreNotEqual(first.Id, second.Id);
        Assert.AreEqual(2, library.List().Count);
    }

    [Test]
    public void Import_IdThatIsNotAGuid_GetsNewId()
    {
        byte[] file = MesaArchive.Write(new TableDocument { Id = "../../fora", Name = "Estranha" }, NoAssets);
        TableDocument table = library.Import(file);
        Assert.IsTrue(Guid.TryParse(table.Id, out _));
        Assert.IsTrue(File.Exists(library.PathOf(table.Id)));
    }

    [Test]
    public void PathOf_IdThatIsNotAGuid_Throws()
    {
        Assert.Throws<ArgumentException>(() => library.PathOf("../../fora"));
    }

    [TestCase(null, "Mesa sem nome")]
    [TestCase("   ", "Mesa sem nome")]
    [TestCase("  Frota  ", "Frota")]
    public void CleanName_Input_ReturnsExpected(string input, string expected)
    {
        Assert.AreEqual(expected, TableLibrary.CleanName(input));
    }

    [Test]
    public void CleanName_TooLong_IsCut()
    {
        Assert.AreEqual(TableLibrary.MaxNameLength, TableLibrary.CleanName(new string('a', 200)).Length);
    }

    [Test]
    public void Import_NotAMesaFile_ThrowsAndAddsNothing()
    {
        Assert.Throws<SaveCorruptException>(() => library.Import(Encoding.UTF8.GetBytes("isto não é uma mesa")));
        Assert.AreEqual(0, library.List().Count);
    }

    [Test]
    public void Export_ThenImportInOtherLibrary_KeepsNameAndAssets()
    {
        var table = new TableDocument { Name = "Viajante" };
        var assets = new Dictionary<string, byte[]> { { "abc", new byte[] { 1, 2, 3 } } };
        library.Save(table, assets, null);

        var other = new TableLibrary(Path.Combine(folder, "outra"));
        TableDocument imported = other.Import(library.Export(table.Id));
        MesaContents loaded = other.Load(imported.Id);

        Assert.AreEqual("Viajante", loaded.Table.Name);
        CollectionAssert.AreEqual(assets["abc"], loaded.Assets["abc"]);
    }

    [Test]
    public void Export_DamagedFileWithBackup_ExportsTheBackup()
    {
        TableDocument table = library.Create("Reserva");
        library.Rename(table.Id, "Reserva");
        File.WriteAllBytes(library.PathOf(table.Id), Encoding.UTF8.GetBytes("estragado"));

        MesaContents exported = MesaArchive.Read(library.Export(table.Id));
        Assert.AreEqual("Reserva", exported.Table.Name);
    }

    [TestCase("Frota: parte 1/2?", "Frota_ parte 1_2_.mesa")]
    [TestCase("   ", "Mesa sem nome.mesa")]
    public void FileNameOf_Name_ReturnsSafeFileName(string name, string expected)
    {
        Assert.AreEqual(expected, TableLibrary.FileNameOf(name));
    }
}
