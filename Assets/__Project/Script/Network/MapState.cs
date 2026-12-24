using System;
using Unity.Collections;
using Unity.Netcode;

public class MapState : INetworkSerializable, IEquatable<MapState>
{
    public FixedString64Bytes Hash;
    public FixedString64Bytes PreviewHash;
    public int Width;
    public int Height;
    public float PixelsPerCell;
    public float OffsetX;
    public float OffsetY;
    public MapTileSet Tiles;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Hash);
        serializer.SerializeValue(ref PreviewHash);
        serializer.SerializeValue(ref Width);
        serializer.SerializeValue(ref Height);
        serializer.SerializeValue(ref PixelsPerCell);
        serializer.SerializeValue(ref OffsetX);
        serializer.SerializeValue(ref OffsetY);
        serializer.SerializeValue(ref Tiles);
    }

    public bool Equals(MapState other) =>
        other != null && Hash == other.Hash && PreviewHash == other.PreviewHash &&
        Width == other.Width && Height == other.Height &&
        PixelsPerCell == other.PixelsPerCell && OffsetX == other.OffsetX && OffsetY == other.OffsetY &&
        Tiles.Equals(other.Tiles);
}
