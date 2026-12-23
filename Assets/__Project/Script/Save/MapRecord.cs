using System;
using System.Collections.Generic;
public class MapRecord
{
    public string Id = Guid.NewGuid().ToString();
    public string Name = "Mapa";
    public string ImageHash = "";
    public float PixelsPerCell = 70f;
    public float OffsetX;
    public float OffsetY;
    public float CellSize = 1.5f;
    public byte[] Walls;
    public List<TokenRecord> Tokens = new List<TokenRecord>();
}
