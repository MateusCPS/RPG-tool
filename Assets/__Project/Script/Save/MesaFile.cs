using System;
using System.Collections.Generic;
using System.IO;

public static class MesaFile
{
    public static void Save(string path, TableDocument table, IReadOnlyDictionary<string, byte[]> assets)
    {
        table.Version += 1;
        table.UpdatedAtUtc = DateTime.UtcNow;
        SafeFile.Write(path, MesaArchive.Write(table, assets), bytes => MesaArchive.Read(bytes));
    }

    public static MesaContents Load(string path)
    {
        try
        {
            return MesaArchive.Read(File.ReadAllBytes(path));
        }
        catch (Exception e) when (e is SaveCorruptException || e is IOException)
        {
            // Mais novo (SaveTooNewException) não entra aqui: não é defeito, é o jogo que precisa atualizar.
            string backup = SafeFile.BackupPath(path);
            if (!File.Exists(backup)) throw;

            MesaContents contents = MesaArchive.Read(File.ReadAllBytes(backup));
            contents.FromBackup = true;
            return contents;
        }
    }
}
