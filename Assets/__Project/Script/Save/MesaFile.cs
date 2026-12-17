using System;
using System.Collections.Generic;
using System.IO;

public static class MesaFile
{
    public static void Save(string path, TableDocument table, IReadOnlyDictionary<string, byte[]> assets, byte[] thumbnail = null)
    {
        table.Version += 1;
        table.UpdatedAtUtc = DateTime.UtcNow;
        SafeFile.Write(path, MesaArchive.Write(table, assets, thumbnail), bytes => MesaArchive.Read(bytes));
    }

    public static MesaContents Load(string path) => WithBackup(path, p => MesaArchive.Read(File.ReadAllBytes(p)));

    public static MesaContents LoadSummary(string path) => WithBackup(path, p =>
    {
        using (FileStream stream = File.OpenRead(p)) return MesaArchive.ReadSummary(stream);
    });

    static MesaContents WithBackup(string path, Func<string, MesaContents> read)
    {
        try
        {
            return read(path);
        }
        catch (Exception e) when (e is SaveCorruptException || e is IOException)
        {
            string backup = SafeFile.BackupPath(path);
            if (!File.Exists(backup)) throw;

            MesaContents contents = read(backup);
            contents.FromBackup = true;
            return contents;
        }
    }
}
