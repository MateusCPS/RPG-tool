using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class ChatSync : NetworkBehaviour
{
    const string OfflineName = "Você";

    [SerializeField] PlayerRoster roster;
    [SerializeField] int maxEntries = 200;

    readonly List<ChatEntry> entries = new List<ChatEntry>();
    readonly HashSet<ulong> listeners = new HashSet<ulong>();
    readonly System.Random random = new System.Random();

    public event Action<ChatEntry> Added;
    public event Action Cleared;

    public int MaxEntries => maxEntries;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            NetworkManager.OnClientDisconnectCallback += Forget;
            return;
        }

        Clear();
        AskHistoryRpc();
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            NetworkManager.OnClientDisconnectCallback -= Forget;
            listeners.Clear();
            return;
        }

        Clear();
    }

    public void Send(string text, bool secret)
    {
        if (IsSpawned)
        {
            SayRpc(text, secret);
            return;
        }

        if (!TryWrite(OfflineName, TableRole.Master, text, true, out ChatEntry entry)) return;
        entry.Secret = true;
        Add(entry);
    }

    [Rpc(SendTo.Server)]
    void SayRpc(string text, bool secret, RpcParams rpcParams = default)
    {
        ulong sender = rpcParams.Receive.SenderClientId;
        if (!roster.TryGetPlayerId(sender, out string playerId)) return;

        TableRole role = sender == NetworkManager.ServerClientId ? TableRole.Master : TableRole.Player;
        if (!TryWrite(roster.NameOf(playerId), role, text, secret, out ChatEntry entry)) return;

        Add(entry);
        if (entry.Secret) return;
        foreach (ulong client in listeners) ShowRpc(entry, RpcTarget.Single(client, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.Server)]
    void AskHistoryRpc(RpcParams rpcParams = default)
    {
        ulong client = rpcParams.Receive.SenderClientId;
        if (!listeners.Add(client)) return;

        foreach (ChatEntry entry in entries)
            if (!entry.Secret) ShowRpc(entry, RpcTarget.Single(client, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void ShowRpc(ChatEntry entry, RpcParams rpcParams) => Add(entry);

    bool TryWrite(string author, TableRole role, string text, bool secret, out ChatEntry entry)
    {
        string clean = ChatRules.Clean(text);
        entry = ChatEntry.Message(author, clean);
        if (clean.Length == 0) return false;
        if (!PermissionRules.CanRollDice(role)) return true;
        if (!ChatRules.TryReadRoll(clean, out string label, out DiceFormula formula)) return true;

        entry.Label = label;
        entry.Text = formula.ToString();
        entry.Dice = DiceRoll.Throw(formula, sides => random.Next(1, sides + 1));
        entry.Secret = secret && PermissionRules.CanRollInSecret(role);
        return true;
    }

    void Add(ChatEntry entry)
    {
        if (entries.Count >= maxEntries) entries.RemoveAt(0);
        entries.Add(entry);
        Added?.Invoke(entry);
    }

    void Clear()
    {
        entries.Clear();
        Cleared?.Invoke();
    }

    void Forget(ulong clientId) => listeners.Remove(clientId);
}
