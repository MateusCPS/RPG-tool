using System;

public static class FogPaintPacking
{
    public static int PackedLength(int cells) => (cells + 3) / 4;

    public static void Pack(CellPaint[] painted, byte[] packed)
    {
        if (packed.Length != PackedLength(painted.Length)) throw new ArgumentException("Tamanho do pacote não bate com a pintura.");

        Array.Clear(packed, 0, packed.Length);
        for (int i = 0; i < painted.Length; i++)
            packed[i >> 2] |= (byte)(((byte)painted[i] & 3) << ((i & 3) * 2));
    }

    public static void Unpack(byte[] packed, CellPaint[] painted)
    {
        if (packed.Length != PackedLength(painted.Length)) throw new ArgumentException("Tamanho do pacote não bate com a pintura.");

        for (int i = 0; i < painted.Length; i++)
            painted[i] = (CellPaint)((packed[i >> 2] >> ((i & 3) * 2)) & 3);
    }
}
