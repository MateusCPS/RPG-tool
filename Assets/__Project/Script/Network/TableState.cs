using System;
using Unity.Netcode;

public struct TableState : INetworkSerializable, IEquatable<TableState>
{
    public int Mode;
    public bool GridVisible;
    public bool CombatActive;
    public int Round;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Mode);
        serializer.SerializeValue(ref GridVisible);
        serializer.SerializeValue(ref CombatActive);
        serializer.SerializeValue(ref Round);
    }

    public bool Equals(TableState other) =>
        Mode == other.Mode && GridVisible == other.GridVisible &&
        CombatActive == other.CombatActive && Round == other.Round;
}
