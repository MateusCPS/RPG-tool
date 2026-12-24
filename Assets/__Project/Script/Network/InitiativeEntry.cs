using System;
using Unity.Netcode;

public struct InitiativeEntry : INetworkSerializable, IEquatable<InitiativeEntry>
{
    public string Id;
    public string Name;
    public string ImageHash;
    public int Value;
    public bool Mine;
    public bool Hidden;
    public bool Away;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Id);
        serializer.SerializeValue(ref Name);
        serializer.SerializeValue(ref ImageHash);
        serializer.SerializeValue(ref Value);
        serializer.SerializeValue(ref Mine);
    }

    public bool Equals(InitiativeEntry other) =>
        Id == other.Id && Name == other.Name && ImageHash == other.ImageHash && Value == other.Value &&
        Mine == other.Mine && Hidden == other.Hidden && Away == other.Away;
}
