using System;
using Unity.Netcode;

public struct ChatEntry : INetworkSerializable
{
    public string Author;
    public string Label;
    public string Text;
    public ushort[] Dice;
    public bool Secret;

    public bool IsRoll => Dice != null && Dice.Length > 0;

    public static ChatEntry Message(string author, string text) => new ChatEntry
    {
        Author = author,
        Label = "",
        Text = text,
        Dice = Array.Empty<ushort>()
    };

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref Author);
        serializer.SerializeValue(ref Label);
        serializer.SerializeValue(ref Text);
        serializer.SerializeValue(ref Dice);
    }
}
