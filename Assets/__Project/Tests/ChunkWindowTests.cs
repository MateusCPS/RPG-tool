using System;
using NUnit.Framework;

public class ChunkWindowTests
{
    const int Chunk = 4096;
    const int Window = 8;

    [Test]
    public void Constructor_ExactMultiple_CountsChunks()
    {
        var window = new ChunkWindow(Chunk * 2, Chunk);

        Assert.AreEqual(2, window.ChunkCount);
    }

    [Test]
    public void LengthOf_LastChunk_ReturnsRemainder()
    {
        var window = new ChunkWindow(9000, Chunk);

        Assert.AreEqual(3, window.ChunkCount);
        Assert.AreEqual(Chunk, window.LengthOf(1));
        Assert.AreEqual(9000 - 2 * Chunk, window.LengthOf(2));
    }

    [TestCase(0, Chunk)]
    [TestCase(Chunk, 0)]
    public void Constructor_ZeroSize_Throws(int totalLength, int chunkSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ChunkWindow(totalLength, chunkSize));
    }

    [Test]
    public void TryTakeRange_AfterFirstChunk_FillsWindow()
    {
        var window = new ChunkWindow(Chunk * 20, Chunk);
        window.MarkReceived(0, Chunk);

        Assert.IsTrue(window.TryTakeRange(Window, out int first, out int count));
        Assert.AreEqual(1, first);
        Assert.AreEqual(Window, count);
    }

    [Test]
    public void TryTakeRange_WindowFull_ReturnsFalse()
    {
        var window = new ChunkWindow(Chunk * 20, Chunk);
        window.TryTakeRange(Window, out _, out _);

        Assert.IsFalse(window.TryTakeRange(Window, out _, out _));
    }

    [Test]
    public void MarkReceived_OneArrives_OpensOneSlot()
    {
        var window = new ChunkWindow(Chunk * 20, Chunk);
        window.TryTakeRange(Window, out _, out _);
        window.MarkReceived(0, Chunk);

        Assert.IsTrue(window.TryTakeRange(Window, out int first, out int count));
        Assert.AreEqual(Window, first);
        Assert.AreEqual(1, count);
    }

    [Test]
    public void TryTakeRange_NearTheEnd_StopsAtLastChunk()
    {
        var window = new ChunkWindow(Chunk * 3, Chunk);
        window.MarkReceived(0, Chunk);

        window.TryTakeRange(Window, out int first, out int count);

        Assert.AreEqual(1, first);
        Assert.AreEqual(2, count);
    }

    [Test]
    public void TryTakeRange_AllReceived_ReturnsFalse()
    {
        var window = new ChunkWindow(Chunk, Chunk);
        window.MarkReceived(0, Chunk);

        Assert.IsFalse(window.TryTakeRange(Window, out _, out _));
    }

    [Test]
    public void MarkReceived_Duplicate_ReturnsFalse()
    {
        var window = new ChunkWindow(Chunk * 3, Chunk);

        Assert.IsTrue(window.MarkReceived(1, Chunk));
        Assert.IsFalse(window.MarkReceived(1, Chunk));
        Assert.AreEqual(1, window.ReceivedCount);
    }

    [Test]
    public void MarkReceived_WrongLength_ReturnsFalse()
    {
        var window = new ChunkWindow(9000, Chunk);

        Assert.IsFalse(window.MarkReceived(2, Chunk));
        Assert.AreEqual(0, window.ReceivedCount);
    }

    [TestCase(-1)]
    [TestCase(3)]
    public void MarkReceived_OutOfRange_ReturnsFalse(int index)
    {
        var window = new ChunkWindow(Chunk * 3, Chunk);

        Assert.IsFalse(window.MarkReceived(index, Chunk));
    }

    [Test]
    public void IsComplete_AllChunksReceived_ReturnsTrue()
    {
        var window = new ChunkWindow(9000, Chunk);
        window.MarkReceived(0, Chunk);
        window.MarkReceived(2, 9000 - 2 * Chunk);

        Assert.IsFalse(window.IsComplete);
        window.MarkReceived(1, Chunk);
        Assert.IsTrue(window.IsComplete);
    }

    [Test]
    public void Restart_WithGap_RequestsFromFirstMissing()
    {
        var window = new ChunkWindow(Chunk * 10, Chunk);
        window.TryTakeRange(Window, out _, out _);
        window.MarkReceived(0, Chunk);
        window.MarkReceived(1, Chunk);
        window.MarkReceived(3, Chunk);

        window.Restart();

        Assert.IsTrue(window.TryTakeRange(Window, out int first, out int count));
        Assert.AreEqual(2, first);
        Assert.AreEqual(1, count);
    }

    [Test]
    public void OffsetOf_Index_ReturnsBytePosition()
    {
        var window = new ChunkWindow(Chunk * 3, Chunk);

        Assert.AreEqual(2 * Chunk, window.OffsetOf(2));
    }
}