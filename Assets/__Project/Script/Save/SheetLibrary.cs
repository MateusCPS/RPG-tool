using System;
using System.Collections.Generic;
using System.IO;

public class SheetLibrary
{
    public const string Extension = ".ficha";

    public string Folder { get; }

    public SheetLibrary(string folder)
    {
        Folder = folder;
        Directory.CreateDirectory(folder);
    }

    public string PathOf(string id)
    {
        if (!Guid.TryParse(id, out _)) throw new ArgumentException($"Id de ficha inválido: {id}");
        return Path.Combine(Folder, id + Extension);
    }

    public bool Exists(string id) => Guid.TryParse(id, out _) && File.Exists(PathOf(id));

    public List<SheetEntry> List()
    {
        var entries = new List<SheetEntry>();
        foreach (string path in Directory.GetFiles(Folder))
        {
            if (!string.Equals(Path.GetExtension(path), Extension, StringComparison.OrdinalIgnoreCase)) continue;
            if (!Guid.TryParse(Path.GetFileNameWithoutExtension(path), out _)) continue;
            entries.Add(ReadEntry(path));
        }

        Sort(entries);
        return entries;
    }

    public static void Sort(List<SheetEntry> entries) => entries.Sort(Compare);

    public void Save(CharacterSheet sheet, byte[] portrait)
    {
        sheet.Version += 1;
        sheet.UpdatedAtUtc = DateTime.UtcNow;
        Write(sheet, portrait);
    }

    public void SaveAsIs(CharacterSheet sheet, byte[] portrait) => Write(sheet, portrait);

    public SheetContents Load(string id)
    {
        SheetContents contents = Read(PathOf(id));
        contents.Sheet.Id = id;
        return contents;
    }

    public CharacterSheet Duplicate(string id) => SaveCopy(Load(id));

    public void Delete(string id)
    {
        string path = PathOf(id);
        DeleteIfExists(path);
        DeleteIfExists(SafeFile.BackupPath(path));
        DeleteIfExists(SafeFile.TempPath(path));
    }

    public byte[] Export(string id)
    {
        SheetContents contents = Load(id);
        return SheetArchive.Write(contents.Sheet, contents.Portrait);
    }

    public CharacterSheet Import(SheetContents contents, bool asCopy)
    {
        CharacterSheet sheet = contents.Sheet;
        sheet.Id = (Guid.TryParse(sheet.Id, out Guid id) ? id : Guid.NewGuid()).ToString();
        if (asCopy && Exists(sheet.Id)) return SaveCopy(contents);

        Write(sheet, contents.Portrait);
        return sheet;
    }

    public static string FileNameOf(string name) =>
        Path.ChangeExtension(TableLibrary.FileNameOf(SheetRules.CleanName(name)), Extension);

    CharacterSheet SaveCopy(SheetContents contents)
    {
        CharacterSheet copy = SheetLink.Unlinked(contents.Sheet);
        copy.Id = Guid.NewGuid().ToString();
        copy.Name += " (cópia)";
        copy.Version = 0;
        Save(copy, contents.Portrait);
        return copy;
    }

    void Write(CharacterSheet sheet, byte[] portrait)
    {
        SheetRules.Clean(sheet);
        SafeFile.Write(PathOf(sheet.Id), SheetArchive.Write(sheet, portrait), bytes => SheetArchive.Read(bytes));
    }

    static SheetContents Read(string path)
    {
        try
        {
            return SheetArchive.Read(File.ReadAllBytes(path));
        }
        catch (Exception e) when (e is SaveCorruptException || e is IOException)
        {
            string backup = SafeFile.BackupPath(path);
            if (!File.Exists(backup)) throw;

            SheetContents contents = SheetArchive.Read(File.ReadAllBytes(backup));
            contents.FromBackup = true;
            return contents;
        }
    }

    static SheetEntry ReadEntry(string path)
    {
        var entry = new SheetEntry { Id = Path.GetFileNameWithoutExtension(path) };
        try
        {
            SheetContents contents = Read(path);
            contents.Sheet.Id = entry.Id;
            entry.Sheet = contents.Sheet;
            entry.Portrait = contents.Portrait;
            entry.FromBackup = contents.FromBackup;
        }
        catch (SaveTooNewException)
        {
            entry.Problem = "Feita numa versão mais nova do jogo.";
        }
        catch (Exception e) when (e is SaveCorruptException || e is IOException)
        {
            entry.Problem = "Arquivo danificado.";
        }
        return entry;
    }

    static int Compare(SheetEntry a, SheetEntry b)
    {
        if (!a.CanOpen || !b.CanOpen) return b.CanOpen.CompareTo(a.CanOpen);
        if (a.Sheet.Status != b.Sheet.Status) return a.Sheet.Status.CompareTo(b.Sheet.Status);
        return string.Compare(a.Sheet.Name, b.Sheet.Name, StringComparison.CurrentCultureIgnoreCase);
    }

    static void DeleteIfExists(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }
}
