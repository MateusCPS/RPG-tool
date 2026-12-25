using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;

public class SheetLibraryTests
{
    static readonly byte[] Portrait = { 9, 8, 7 };

    string folder;
    SheetLibrary library;

    [SetUp]
    public void SetUp()
    {
        folder = Path.Combine(Path.GetTempPath(), "fichas-tests-" + Guid.NewGuid().ToString("N"));
        library = new SheetLibrary(folder);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(folder, true);

    CharacterSheet Create(SheetKind kind, string name)
    {
        var sheet = new CharacterSheet { Kind = kind, Name = name };
        library.Save(sheet, null);
        return sheet;
    }

    [Test]
    public void Save_NewSheet_AppearsInListWithNameAndKind()
    {
        CharacterSheet sheet = Create(SheetKind.Creature, "Goblin");
        List<SheetEntry> entries = library.List();
        Assert.AreEqual(1, entries.Count);
        Assert.AreEqual(sheet.Id, entries[0].Id);
        Assert.AreEqual("Goblin", entries[0].Sheet.Name);
        Assert.AreEqual(SheetKind.Creature, entries[0].Sheet.Kind);
    }

    [Test]
    public void List_ManySheets_AreInAlphabeticalOrder()
    {
        Create(SheetKind.Creature, "orc");
        Create(SheetKind.Creature, "Goblin");
        Create(SheetKind.Creature, "Zumbi");
        List<SheetEntry> entries = library.List();
        Assert.AreEqual("Goblin", entries[0].Sheet.Name);
        Assert.AreEqual("orc", entries[1].Sheet.Name);
        Assert.AreEqual("Zumbi", entries[2].Sheet.Name);
    }

    [Test]
    public void Save_ThenLoad_KeepsPortraitAndRaisesVersion()
    {
        CharacterSheet sheet = Create(SheetKind.Character, "Thorin");
        sheet.Hp = 7;
        library.Save(sheet, Portrait);
        SheetContents contents = library.Load(sheet.Id);
        Assert.AreEqual(2, contents.Sheet.Version);
        Assert.AreEqual(7, contents.Sheet.Hp);
        CollectionAssert.AreEqual(Portrait, contents.Portrait);
    }

    [Test]
    public void Load_DamagedFile_UsesTheBackup()
    {
        CharacterSheet sheet = Create(SheetKind.Character, "Thorin");
        library.Save(sheet, null);
        File.WriteAllText(library.PathOf(sheet.Id), "estragado");
        SheetContents contents = library.Load(sheet.Id);
        Assert.IsTrue(contents.FromBackup);
        Assert.AreEqual("Thorin", contents.Sheet.Name);
    }

    [Test]
    public void List_DamagedFile_ShowsProblemAndCannotOpen()
    {
        File.WriteAllBytes(library.PathOf(Guid.NewGuid().ToString()), Encoding.UTF8.GetBytes("não sou um zip"));
        Create(SheetKind.Character, "Ana");
        List<SheetEntry> entries = library.List();
        Assert.AreEqual(2, entries.Count);
        Assert.IsTrue(entries[0].CanOpen);
        Assert.IsFalse(entries[1].CanOpen);
    }

    [Test]
    public void Duplicate_ExistingSheet_NewIdSamePortrait()
    {
        CharacterSheet sheet = Create(SheetKind.Creature, "Goblin");
        library.Save(sheet, Portrait);
        CharacterSheet copy = library.Duplicate(sheet.Id);
        Assert.AreNotEqual(sheet.Id, copy.Id);
        Assert.AreEqual("Goblin (cópia)", copy.Name);
        CollectionAssert.AreEqual(Portrait, library.Load(copy.Id).Portrait);
        Assert.AreEqual(2, library.List().Count);
    }

    [Test]
    public void SaveAsIs_SheetFromTheTable_KeepsVersionAndLink()
    {
        CharacterSheet sheet = Create(SheetKind.Character, "Thorin");
        CharacterSheet onTable = SheetSerializer.Copy(sheet);
        onTable.Version = 8;
        library.SaveAsIs(SheetLink.Follow(onTable, "token-1"), Portrait);
        CharacterSheet back = library.Load(sheet.Id).Sheet;
        Assert.AreEqual(8, back.Version);
        Assert.AreEqual(sheet.UpdatedAtUtc, back.UpdatedAtUtc);
        Assert.IsTrue(SheetLink.IsFollowing(back, onTable, "token-1"));
    }

    [Test]
    public void Duplicate_SheetLinkedToTheTable_CopyIsFree()
    {
        CharacterSheet sheet = Create(SheetKind.Character, "Thorin");
        library.SaveAsIs(SheetLink.Follow(sheet, "token-1"), null);
        CharacterSheet copy = library.Duplicate(sheet.Id);
        Assert.AreEqual("", copy.SyncedToken);
        Assert.AreEqual(0, copy.SyncedVersion);
        Assert.AreEqual("token-1", library.Load(sheet.Id).Sheet.SyncedToken);
    }

    [Test]
    public void Delete_ExistingSheet_RemovesFileAndBackup()
    {
        CharacterSheet sheet = Create(SheetKind.Character, "Ana");
        library.Save(sheet, null);
        library.Delete(sheet.Id);
        Assert.AreEqual(0, Directory.GetFiles(folder).Length);
    }

    [Test]
    public void Import_SheetFromAnotherComputer_KeepsIdVersionAndDate()
    {
        CharacterSheet sheet = Create(SheetKind.Character, "Ana");
        DateTime saved = sheet.UpdatedAtUtc;
        byte[] file = library.Export(sheet.Id);
        library.Delete(sheet.Id);
        library.Import(SheetArchive.Read(file), false);
        CharacterSheet back = library.Load(sheet.Id).Sheet;
        Assert.AreEqual(1, back.Version);
        Assert.AreEqual(saved, back.UpdatedAtUtc);
    }

    [Test]
    public void Import_SameSheet_ReplacesWhenAskedTo()
    {
        CharacterSheet sheet = Create(SheetKind.Character, "Ana");
        SheetContents newer = SheetArchive.Read(library.Export(sheet.Id));
        newer.Sheet.Name = "Ana, nível 2";
        library.Import(newer, false);
        Assert.AreEqual(1, library.List().Count);
        Assert.AreEqual("Ana, nível 2", library.List()[0].Sheet.Name);
    }

    [Test]
    public void Import_SameSheetAsCopy_KeepsBoth()
    {
        CharacterSheet sheet = Create(SheetKind.Character, "Ana");
        CharacterSheet copy = library.Import(SheetArchive.Read(library.Export(sheet.Id)), true);
        Assert.AreNotEqual(sheet.Id, copy.Id);
        Assert.AreEqual(2, library.List().Count);
    }

    [Test]
    public void Import_InvalidId_GetsANewOne()
    {
        var contents = new SheetContents { Sheet = new CharacterSheet { Id = "../../fora", Name = "Ana" } };
        CharacterSheet sheet = library.Import(contents, false);
        Assert.IsTrue(Guid.TryParse(sheet.Id, out _));
        Assert.IsTrue(library.Exists(sheet.Id));
    }

    [Test]
    public void Read_PortraitTooBig_ThrowsCorrupt()
    {
        byte[] file = SheetArchive.Write(new CharacterSheet(), new byte[SheetArchive.MaxPortraitBytes + 1]);
        Assert.Throws<SaveCorruptException>(() => SheetArchive.Read(file));
    }

    [Test]
    public void FileNameOf_InvalidChars_AreReplaced() =>
        Assert.AreEqual("Ana_ a 1.5.ficha", SheetLibrary.FileNameOf("Ana: a 1.5"));

    [Test]
    public void List_RetiredFallenAndDamaged_ComeAfterTheActiveOnes()
    {
        CharacterSheet retired = Create(SheetKind.Character, "Aldo");
        retired.Status = SheetStatus.Retired;
        library.Save(retired, null);
        CharacterSheet fallen = Create(SheetKind.Character, "Abel");
        fallen.Status = SheetStatus.Fallen;
        library.Save(fallen, null);
        Create(SheetKind.Character, "Zeca");
        File.WriteAllText(library.PathOf(Guid.NewGuid().ToString()), "lixo");

        List<SheetEntry> entries = library.List();
        Assert.AreEqual("Zeca", entries[0].Sheet.Name);
        Assert.AreEqual("Aldo", entries[1].Sheet.Name);
        Assert.AreEqual("Abel", entries[2].Sheet.Name);
        Assert.IsFalse(entries[3].CanOpen);
    }
}
