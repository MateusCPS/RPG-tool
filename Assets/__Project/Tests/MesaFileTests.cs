using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using NUnit.Framework;

public class MesaFileTests
{
    static readonly Dictionary<string, byte[]> NoAssets = new Dictionary<string, byte[]>();

    string folder;
    string path;

    [SetUp]
    public void SetUp()
    {
        folder = Path.Combine(Path.GetTempPath(), "mesa-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        path = Path.Combine(folder, "teste.mesa");
    }

    [TearDown]
    public void TearDown() => Directory.Delete(folder, true);

    static TableDocument Table(string name) => new TableDocument { Name = name };

    static byte[] ZipWith(string entryName, string text)
    {
        using (var memory = new MemoryStream())
        {
            using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
            using (var writer = new StreamWriter(zip.CreateEntry(entryName).Open()))
                writer.Write(text);
            return memory.ToArray();
        }
    }

    [Test]
    public void Archive_RoundTrip_KeepsTableAndAssets()
    {
        var assets = new Dictionary<string, byte[]> { { "abc123", new byte[] { 1, 2, 3, 250 } } };
        MesaContents read = MesaArchive.Read(MesaArchive.Write(Table("Acampamento"), assets));
        Assert.AreEqual("Acampamento", read.Table.Name);
        CollectionAssert.AreEqual(assets["abc123"], read.Assets["abc123"]);
    }

    [Test]
    public void Archive_NotAZip_ThrowsCorrupt()
    {
        Assert.Throws<SaveCorruptException>(() => MesaArchive.Read(Encoding.UTF8.GetBytes("não sou um zip")));
    }

    [Test]
    public void Archive_WithoutTable_ThrowsCorrupt()
    {
        Assert.Throws<SaveCorruptException>(() => MesaArchive.Read(ZipWith("outro.txt", "oi")));
    }

    [Test]
    public void Save_ThenLoad_ReturnsSameTableAndCountsVersion()
    {
        MesaFile.Save(path, Table("Acampamento"), NoAssets);
        MesaContents loaded = MesaFile.Load(path);
        Assert.AreEqual("Acampamento", loaded.Table.Name);
        Assert.AreEqual(1, loaded.Table.Version);
        Assert.IsFalse(loaded.FromBackup);
    }

    [Test]
    public void Save_Twice_KeepsPreviousAsBackupAndNoTemp()
    {
        MesaFile.Save(path, Table("Primeira"), NoAssets);
        MesaFile.Save(path, Table("Segunda"), NoAssets);
        Assert.AreEqual("Primeira", MesaArchive.Read(File.ReadAllBytes(SafeFile.BackupPath(path))).Table.Name);
        Assert.IsFalse(File.Exists(SafeFile.TempPath(path)));
    }

    [Test]
    public void Load_CorruptFile_FallsBackToBackup()
    {
        MesaFile.Save(path, Table("Primeira"), NoAssets);
        MesaFile.Save(path, Table("Segunda"), NoAssets);
        File.WriteAllText(path, "lixo");

        MesaContents loaded = MesaFile.Load(path);
        Assert.AreEqual("Primeira", loaded.Table.Name);
        Assert.IsTrue(loaded.FromBackup);
    }

    [Test]
    public void Load_MissingFile_FallsBackToBackup()
    {
        MesaFile.Save(path, Table("Primeira"), NoAssets);
        MesaFile.Save(path, Table("Segunda"), NoAssets);
        File.Delete(path);

        Assert.IsTrue(MesaFile.Load(path).FromBackup);
    }

    [Test]
    public void Load_CorruptWithoutBackup_Throws()
    {
        File.WriteAllText(path, "lixo");
        Assert.Throws<SaveCorruptException>(() => MesaFile.Load(path));
    }

    [Test]
    public void Load_NewerFormat_DoesNotUseBackup()
    {
        MesaFile.Save(path, Table("Primeira"), NoAssets);
        MesaFile.Save(path, Table("Segunda"), NoAssets);
        File.WriteAllBytes(path, ZipWith("mesa.json", "{\"format\": 99}"));

        Assert.Throws<SaveTooNewException>(() => MesaFile.Load(path));
    }

    [Test]
    public void Write_FailedCheck_KeepsOriginalAndRemovesTemp()
    {
        MesaFile.Save(path, Table("Original"), NoAssets);

        Assert.Throws<SaveCorruptException>(() =>
            SafeFile.Write(path, Encoding.UTF8.GetBytes("lixo"), bytes => MesaArchive.Read(bytes)));

        Assert.AreEqual("Original", MesaFile.Load(path).Table.Name);
        Assert.IsFalse(File.Exists(SafeFile.TempPath(path)));
    }
}
