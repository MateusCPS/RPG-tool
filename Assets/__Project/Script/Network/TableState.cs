using System;
using Unity.Collections;
using Unity.Netcode;

public struct TableState : INetworkSerializable, IEquatable<TableState>
{
    public int Mode;
    public bool GridVisible;
    public float PixelsPerCell;
    public float OffsetX;
    public float OffsetY;
    public FixedString64Bytes MapHash;
    public FixedString64Bytes MapPreviewHash;
    public int MapWidth;
    public int MapHeight;
    public bool CombatActive;
    public int Round;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Mode);
        serializer.SerializeValue(ref GridVisible);
        serializer.SerializeValue(ref PixelsPerCell);
        serializer.SerializeValue(ref OffsetX);
        serializer.SerializeValue(ref OffsetY);
        serializer.SerializeValue(ref MapHash);
        serializer.SerializeValue(ref MapPreviewHash);
        serializer.SerializeValue(ref MapWidth);
        serializer.SerializeValue(ref MapHeight);
        serializer.SerializeValue(ref CombatActive);
        serializer.SerializeValue(ref Round);
    }

    public bool Equals(TableState other) =>
        Mode == other.Mode && GridVisible == other.GridVisible && 
        PixelsPerCell == other.PixelsPerCell && OffsetX == other.OffsetX && OffsetY == other.OffsetY &&
        MapHash == other.MapHash && MapPreviewHash == other.MapPreviewHash &&
        MapWidth == other.MapWidth && MapHeight == other.MapHeight &&
        CombatActive == other.CombatActive && Round == other.Round;
}
