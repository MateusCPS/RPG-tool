using System;
using System.Collections.Generic;
using System.IO;

public class TableLibrary
{
    public const string Extension = ".mesa";
    public const int MaxNameLength = 60;
    const string DefaultName = "Mesa sem nome";
    const string InvalidFileChars = "<>:\"/\\|?*";

    static readonly Dictionary<string, byte[]> NoAssets = new Dictionary<string, byte[]>();

    public string Folder { get; }

    public TableLibrary(string folder)
    {
        Folder = folder;
        Directory.CreateDirectory(folder);
    }

    public string PathOf(string id)
    {
        if (!Guid.TryParse(id, out _))throw new ArgumentException($"Id de mesa inválido: {id}");
        return Path.Combine(Folder, id + Extension);
    }

    public bool Exists(string id) => Guid.TryParse(id, out _) && File.Exists(PathOf(id));

    public List<TableEntry> List()
    {
        var entries = new List<TableEntry>();
        foreach (string path in Directory.GetFiles(Folder))
        {
            if (!string.Equals(Path.GetExtension(path), Extension, StringComparison.OrdinalIgnoreCase)) continue;
            if (!Guid.TryParse(Path.GetFileNameWithoutExtension(path), out _)) continue;
            entries.Add(ReadEntry(path));
        }

        entries.Sort((a, b) => b.UpdatedAtUtc.CompareTo(a.UpdatedAtUtc));
        return entries;
    }

    public TableDocument Create(string name)
    {
        var table = new TableDocument { Name = CleanName(name) };
        Save(table, NoAssets, null);
        return table;
    }

    public void Save(TableDocument table, IReadOnlyDictionary<string, byte[]> assets, byte[] thumbnail) => 
        MesaFile.Save(PathOf(table.Id), table, assets, thumbnail);

    public MesaContents Load(string id)
    {
        MesaContents contents = MesaFile.Load(PathOf(id));
        contents.Table.Id = id;
        return contents;
    }

    public void Rename(string id, string name)
    {
        MesaContents contents = Load(id);
        contents.Table.Name = CleanName(name);
        Save(contents.Table, contents.Assets, contents.Thumbnail);
    }

    public TableDocument Duplicate(string id, string name)
    {
        MesaContents contents = Load(id);
        TableDocument copy = contents.Table;
        copy.Id = Guid.NewGuid().ToString();
        copy.Name = CleanName(name);
        copy.Version = 0;
        Save(copy, contents.Assets, contents.Thumbnail);
        return copy;
    }

    public void Delete(string id)
    {
        string path = PathOf(id);
        DeleteIfExists(path);
        DeleteIfExists(SafeFile.BackupPath(path));
        DeleteIfExists(SafeFile.TempPath(path));
    }

    public TableDocument Import(byte[] bytes)
    {
        MesaContents contents = MesaArchive.Read(bytes);
        TableDocument table = contents.Table;
        if (!Guid.TryParse(table.Id, out _) || Exists(table.Id))
        {
            bool repeated = Exists(table.Id);
            table.Id = Guid.NewGuid().ToString();
            if (repeated) table.Name = CleanName(table.Name + " (cópia)");
        }

        Save(table, contents.Assets, contents.Thumbnail);
        return table;
    }

    public byte[] Export(string id)
    {
        MesaContents contents = Load(id);
        return MesaArchive.Write(contents.Table, contents.Assets, contents.Thumbnail);
    }

    public static string CleanName(string name)
    {
        string clean = (name ?? "").Trim();
        if (clean.Length == 0) return DefaultName;
        return clean.Length > MaxNameLength ? clean.Substring(0, MaxNameLength).TrimEnd() : clean;
    }

    public static string FileNameOf(string name)
    {
        char[] chars = CleanName(name).ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (chars[i] < ' ' || InvalidFileChars.IndexOf(chars[i]) >= 0) chars[i] = '_';
        return new string(chars) + Extension;
    }

    static TableEntry ReadEntry(string path)
    {
        var entry = new TableEntry { Id = Path.GetFileNameWithoutExtension(path), Name = "Mesa danificada"};
        try
        {
            MesaContents summary = MesaFile.LoadSummary(path);
            entry.Name = summary.Table.Name;
            entry.UpdatedAtUtc = summary.Table.UpdatedAtUtc;
            entry.Thumbnail = summary.Thumbnail;
            entry.FromBackup = summary.FromBackup;
        }
        catch (SaveTooNewException)
        {
            entry.Problem = "Feita numa versão mais nova do jogo.";
            entry.UpdatedAtUtc = File.GetLastWriteTimeUtc(path);
        }
        catch (Exception e) when (e is SaveCorruptException || e is IOException)
        {
            entry.Problem = "Arquivo danificado.";
            entry.UpdatedAtUtc = File.GetLastWriteTimeUtc(path);
        }
        return entry;
    }

    static void DeleteIfExists(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }
}
