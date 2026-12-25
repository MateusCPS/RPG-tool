using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

public static class MesaArchive
{
    const string TableEntry = "mesa.json";
    const string AssetFolder = "assets/";
    const string ThumbnailEntry = "thumb.jpg";

    const CompressionLevel TableCompression = CompressionLevel.Optimal;

    public static byte[] Write(TableDocument table, IReadOnlyDictionary<string, byte[]> assets, byte[] thumbnail = null)
    {
        using (var memory = new MemoryStream())
        {
            using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
            {
                WriteEntry(zip, TableEntry, Encoding.UTF8.GetBytes(TableSerializer.ToJson(table)), TableCompression);
                if (thumbnail != null) WriteEntry(zip, ThumbnailEntry, thumbnail, CompressionLevel.NoCompression); 
                foreach (KeyValuePair<string, byte[]> asset in assets)
                    WriteEntry(zip, AssetFolder + asset.Key, asset.Value, CompressionLevel.NoCompression);
            }
            return memory.ToArray();
        }
    }

    public static MesaContents Read(byte[] bytes)
    {
        using (var stream = new MemoryStream(bytes)) return Read(stream, true);
    }


    public static MesaContents ReadSummary(Stream stream) => Read(stream, false);


    static MesaContents Read(Stream stream, bool withAssets)
    {
        try
        {
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read, true))
            {
                ZipArchiveEntry tableEntry = zip.GetEntry(TableEntry) ?? throw new SaveCorruptException("O arquivo não tem a mesa (mesa.json).", null);

                var contents = new MesaContents
                {
                    Table = TableSerializer.FromJson(Encoding.UTF8.GetString(ReadEntry(tableEntry)))
                };

                ZipArchiveEntry thumbnailEntry = zip.GetEntry(ThumbnailEntry); 
                if (thumbnailEntry != null) contents.Thumbnail = ReadEntry(thumbnailEntry);

                if (!withAssets) return contents; 

                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    if (!entry.FullName.StartsWith(AssetFolder, StringComparison.Ordinal)) continue;
                    if (entry.FullName.Length == AssetFolder.Length) continue;
                    contents.Assets[entry.FullName.Substring(AssetFolder.Length)] = ReadEntry(entry);
                }
                return contents;
            }
        }
        catch (InvalidDataException e)
        {
            throw new SaveCorruptException("O arquivo da mesa está danificado.", e);
        }
    }

    internal static void WriteEntry(ZipArchive zip, string name, byte[] bytes, CompressionLevel level)
    {
        ZipArchiveEntry entry = zip.CreateEntry(name, level);
        using (Stream stream = entry.Open()) stream.Write(bytes, 0, bytes.Length);
    }

    static byte[] ReadEntry(ZipArchiveEntry entry)
    {
        using (Stream stream = entry.Open())
        using (var copy = new MemoryStream())
        {
            stream.CopyTo(copy);
            return copy.ToArray();
        }
    }
}
