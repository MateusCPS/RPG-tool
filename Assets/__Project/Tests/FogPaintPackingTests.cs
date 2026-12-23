using System;
using NUnit.Framework;

public class FogPaintPackingTests
{
    [Test]
    public void PackedLength_FullGrid_Is4KB()
    {
        Assert.AreEqual(4096, FogPaintPacking.PackedLength(128 * 128));
        Assert.AreEqual(1, FogPaintPacking.PackedLength(3));
    }

    [Test]
    public void PackThenUnpack_AllTwoBitValues_RoundTrip()
    {
        var painted = new CellPaint[11];
        for (int i = 0; i < painted.Length; i++) painted[i] = (CellPaint)(i % 4);
        var packed = new byte[FogPaintPacking.PackedLength(painted.Length)];
        var back = new CellPaint[painted.Length];

        FogPaintPacking.Pack(painted, packed);
        FogPaintPacking.Unpack(packed, back);

        for (int i = 0; i < painted.Length; i++) Assert.AreEqual(painted[i], back[i]);
    }

    [Test]
    public void Pack_ReusedBuffer_ClearsOldBits()
    {
        var painted = new CellPaint[4];
        var packed = new byte[] { 255 };
        var back = new CellPaint[4];

        FogPaintPacking.Pack(painted, packed);
        FogPaintPacking.Unpack(packed, back);

        Assert.AreEqual(CellPaint.None, back[3]);
    }

    [Test]
    public void Unpack_WrongLength_Throws()
    {
        Assert.Throws<ArgumentException>(() => FogPaintPacking.Unpack(new byte[2], new CellPaint[16]));
    }
}
