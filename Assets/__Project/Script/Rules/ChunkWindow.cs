using System;

public class ChunkWindow 
{
    readonly bool[] received;
    readonly int totalLength;
    readonly int chunkSize;
    int receivedCount;
    int nextToRequest;
    int inFlight;

    public ChunkWindow(int totalLength, int chunkSize)
    {
        if (totalLength <= 0) throw new ArgumentOutOfRangeException(nameof(totalLength));
        if (chunkSize <= 0) throw new ArgumentOutOfRangeException(nameof(chunkSize));

        this.totalLength = totalLength;
        this.chunkSize = chunkSize;
        received = new bool[(totalLength + chunkSize - 1) / chunkSize];
    }

    public int ChunkCount => received.Length;
    public int ReceivedCount => receivedCount;
    public int InFlight => inFlight;
    public bool IsComplete => receivedCount == received.Length;

    public int OffsetOf(int index) => index * chunkSize;

    public int LengthOf(int index) =>
        index == received.Length - 1 ? totalLength - index * chunkSize : chunkSize;

    public bool TryTakeRange(int windowSize, out int first, out int count)
    {
        first = 0;
        count = 0;

        while (nextToRequest < received.Length && received[nextToRequest]) nextToRequest++;

        int free = windowSize - inFlight;
        if (free <= 0 || nextToRequest >= received.Length) return false;

        first = nextToRequest;
        while (count < free && nextToRequest < received.Length && !received[nextToRequest])
        {
            count++;
            nextToRequest++;
        }

        inFlight += count;
        return true;
    }

    public bool MarkReceived(int index, int length)
    {
        if (index < 0 || index >= received.Length) return false;
        if (inFlight > 0) inFlight--;
        if (received[index] || length != LengthOf(index)) return false;

        received[index] = true;
        receivedCount++;
        return true;
    }

    public void Restart()
    {
        inFlight = 0;
        nextToRequest = 0;
    }
}
