using System;
using Unity.Netcode;

public class FogPaintState : INetworkSerializable, IEquatable<FogPaintState>
{
    public byte DefaultMode;
    public byte[] Packed = Array.Empty<byte>();

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref DefaultMode);
        serializer.SerializeValue(ref Packed);
    }

    public bool Equals(FogPaintState other)
    {
        if (other == null || DefaultMode != other.DefaultMode || Packed.Length != other.Packed.Length) return false;
        for (int i = 0; i < Packed.Length; i++)
            if (Packed[i] != other.Packed[i]) return false;
        return true;
    }
}
