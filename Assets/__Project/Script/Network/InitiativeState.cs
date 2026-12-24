using System;
using Unity.Netcode;

public class InitiativeState : INetworkSerializable, IEquatable<InitiativeState>
{
    public int Round;
    public int Turn = -1;
    public bool MasterTurn;
    public InitiativeEntry[] Entries = Array.Empty<InitiativeEntry>();

    public string TurnId => Turn >= 0 ? Entries[Turn].Id : "";
    public bool IsMyTurn => Turn >= 0 && Entries[Turn].Mine;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Round);
        serializer.SerializeValue(ref Turn);
        serializer.SerializeValue(ref MasterTurn);
        serializer.SerializeValue(ref Entries);
    }

    public bool Equals(InitiativeState other)
    {
        if (other == null || Round != other.Round || Turn != other.Turn || MasterTurn != other.MasterTurn) return false;
        if (Entries.Length != other.Entries.Length) return false;

        for (int i = 0; i < Entries.Length; i++)
            if (!Entries[i].Equals(other.Entries[i])) return false;
        return true;
    }
}
