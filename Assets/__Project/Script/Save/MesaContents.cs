using System.Collections.Generic;

public class MesaContents
{
    public TableDocument Table;
    public Dictionary<string, byte[]> Assets = new Dictionary<string, byte[]>();
    public byte[] Thumbnail;
    public bool FromBackup;
}
