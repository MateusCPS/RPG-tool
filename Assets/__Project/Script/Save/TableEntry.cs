using System;

public class TableEntry
{
    public string Id;
    public string Name;
    public DateTime UpdatedAtUtc;
    public byte[] Thumbnail;
    public bool FromBackup;
    public string Problem;

    public bool CanOpen => Problem == null;
}
