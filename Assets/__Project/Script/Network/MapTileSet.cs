using System;
using Unity.Collections;
using Unity.Netcode;

public struct MapTileSet : INetworkSerializable, IEquatable<MapTileSet>
{
    public const char Separator = '|';

    public FixedString64Bytes MapHash;
    public int TileSize;
    public FixedString4096Bytes Hashes;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref MapHash);
        serializer.SerializeValue(ref TileSize);
        serializer.SerializeValue(ref Hashes);
    }

    public bool Equals(MapTileSet other) =>
        MapHash == other.MapHash && TileSize == other.TileSize && Hashes == other.Hashes;
}
