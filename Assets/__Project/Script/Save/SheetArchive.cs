using System;
using System.IO;
using System.IO.Compression;
using System.Text;

public static class SheetArchive
{
    public const int MaxSheetBytes = 1024 * 1024;
    public const int MaxPortraitBytes = 4 * 1024 * 1024;

    const string SheetFile = "ficha.json";
    const string PortraitFile = "retrato";

    public static byte[] Write(CharacterSheet sheet, byte[] portrait)
    {
        using (var memory = new MemoryStream())
        {
            using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
            {
                byte[] json = Encoding.UTF8.GetBytes(SheetSerializer.ToJson(sheet));
                MesaArchive.WriteEntry(zip, SheetFile, json, CompressionLevel.Optimal);
                if (portrait != null) MesaArchive.WriteEntry(zip, PortraitFile, portrait, CompressionLevel.NoCompression);
            }
            return memory.ToArray();
        }
    }

    public static SheetContents Read(byte[] bytes)
    {
        try
        {
            using (var memory = new MemoryStream(bytes))
            using (var zip = new ZipArchive(memory, ZipArchiveMode.Read))
            {
                ZipArchiveEntry sheet = zip.GetEntry(SheetFile) ?? throw new SaveCorruptException("O arquivo não tem a ficha (ficha.json).", null);
                ZipArchiveEntry portrait = zip.GetEntry(PortraitFile);
                return new SheetContents
                {
                    Sheet = SheetSerializer.FromJson(Encoding.UTF8.GetString(ReadEntry(sheet, MaxSheetBytes))),
                    Portrait = portrait != null ? ReadEntry(portrait, MaxPortraitBytes) : null
                };
            }
        }
        catch (Exception e) when (e is InvalidDataException || e is IOException)
        {
            throw new SaveCorruptException("O arquivo da ficha está danificado.", e);
        }
    }

    static byte[] ReadEntry(ZipArchiveEntry entry, int maxBytes)
    {
        using (Stream stream = entry.Open())
        using (var copy = new MemoryStream())
        {
            var buffer = new byte[16 * 1024];
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (copy.Length + read > maxBytes) throw new SaveCorruptException("A ficha é grande demais.", null);
                copy.Write(buffer, 0, read);
            }
            return copy.ToArray();
        }
    }
}
