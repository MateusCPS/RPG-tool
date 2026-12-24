using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class InitiativeSync : NetworkBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] TokenVisibility visibility;
    [SerializeField] PlayerRoster roster;

    readonly InitiativeOrder order = new InitiativeOrder();
    readonly Dictionary<ulong, InitiativeState> sent = new Dictionary<ulong, InitiativeState>();
    readonly Dictionary<string, HashSet<string>> seenBy = new Dictionary<string, HashSet<string>>();
    readonly List<string> leaving = new List<string>();
    readonly System.Random random = new System.Random();

    public event Action Changed;

    public InitiativeState Shown { get; private set; } = new InitiativeState();
    public string TurnId => order.TurnId;

    void OnEnable()
    {
        tokens.CombatChanged += OnCombatChanged;
        visibility.Checked += OnVisibilityChecked;
    }

    void OnDisable()
    {
        tokens.CombatChanged -= OnCombatChanged;
        visibility.Checked -= OnVisibilityChecked;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            NetworkManager.OnClientDisconnectCallback += Forget;
            return;
        }

        order.Clear();
        Show(new InitiativeState());
        AskRpc();
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            NetworkManager.OnClientDisconnectCallback -= Forget;
            sent.Clear();
            return;
        }

        Show(new InitiativeState());
    }

    public bool Contains(string tokenId) => order.Contains(tokenId);

    public bool CanAdd(string text) =>
        tokens.CanManageTokens && tokens.CombatActive && tokens.SelectedTokenCount > 0 &&
        tokens.IsInPlay(tokens.ScreenSceneId) && InitiativeRules.TryRead(text, out _, out _);

    public void AddSelected(string text)
    {
        if (!CanAdd(text)) return;

        InitiativeRules.TryRead(text, out int value, out DiceFormula formula);
        foreach (TokenView token in tokens.Selection)
            if (!token.IsMark) order.Set(token.Data.id, formula != null ? Roll(formula) : value);
        visibility.MarkDirty();
    }

    public void RemoveSelected()
    {
        if (!tokens.CanManageTokens) return;

        leaving.Clear();
        foreach (TokenView token in tokens.Selection)
            if (!token.IsMark) leaving.Add(token.Data.id);
        RemoveLeaving();
    }

    public void Next()
    {
        if (!tokens.CanManageTokens) return;
        if (order.Next()) tokens.NewRound();
        visibility.MarkDirty();
    }

    public void Back()
    {
        if (!tokens.CanManageTokens) return;
        order.Back();
        visibility.MarkDirty();
    }

    public List<InitiativeRecord> Capture()
    {
        var records = new List<InitiativeRecord>(order.Count);
        for (int i = 0; i < order.Count; i++)
            records.Add(new InitiativeRecord { TokenId = order[i].Id, Value = order[i].Value });
        return records;
    }

    public void Restore(List<InitiativeRecord> records, string turnId)
    {
        order.Clear();
        seenBy.Clear();
        if (tokens.CombatActive)
            foreach (InitiativeRecord record in records) order.Set(record.TokenId, record.Value);
        order.SetTurn(turnId);
        visibility.MarkDirty();
    }

    void OnCombatChanged()
    {
        if (!tokens.CombatActive)
        {
            order.Clear();
            seenBy.Clear();
        }
        visibility.MarkDirty();
    }

    void OnVisibilityChecked()
    {
        if (!tokens.CanManageTokens) return;

        RemoveMissing();
        Show(ReadFor(NetworkManager.ServerClientId, ""));
        if (!IsSpawned || !IsServer) return;

        IReadOnlyList<ulong> clients = NetworkManager.ConnectedClientsIds;
        for (int i = 0; i < clients.Count; i++)
        {
            ulong client = clients[i];
            if (!sent.TryGetValue(client, out InitiativeState last)) continue;
            if (!roster.TryGetPlayerId(client, out string playerId)) continue;

            InitiativeState state = ReadFor(client, playerId);
            if (state.Equals(last)) continue;
            sent[client] = state;
            ShowRpc(state, RpcTarget.Single(client, RpcTargetUse.Temp));
        }
    }

    void RemoveMissing()
    {
        leaving.Clear();
        for (int i = 0; i < order.Count; i++)
            if (tokens.Find(order[i].Id) == null) leaving.Add(order[i].Id);
        RemoveLeaving();
    }

    void RemoveLeaving()
    {
        if (leaving.Count == 0) return;

        bool newRound = false;
        foreach (string id in leaving) newRound |= order.Remove(id);
        if (newRound && order.Count > 0) tokens.NewRound();
        visibility.MarkDirty();
    }

    InitiativeState ReadFor(ulong client, string playerId)
    {
        TableRole role = client == NetworkManager.ServerClientId ? TableRole.Master : TableRole.Player;
        var entries = new List<InitiativeEntry>(order.Count);
        int turn = -1;
        for (int i = 0; i < order.Count; i++)
        {
            InitiativeOrder.Slot slot = order[i];
            TokenView token = tokens.Find(slot.Id);
            TokenData data = token.Data;
            bool hasOwner = !string.IsNullOrEmpty(data.ownerId);
            bool seen = role == TableRole.Player && HasSeen(client, playerId, token);
            if (!PermissionRules.CanSeeInitiative(role, data.hidden, hasOwner, seen)) continue;

            if (slot.Id == order.TurnId) turn = entries.Count;
            entries.Add(new InitiativeEntry
            {
                Id = data.id,
                Name = data.displayName,
                ImageHash = data.imageHash,
                Value = slot.Value,
                Mine = hasOwner && data.ownerId == playerId,
                Hidden = data.hidden,
                Away = role == TableRole.Master && tokens.OffScreenSceneOf(token) != null
            });
        }

        return new InitiativeState
        {
            Round = tokens.Round,
            Turn = turn,
            MasterTurn = turn < 0 && order.TurnId.Length > 0,
            Entries = entries.ToArray()
        };
    }

    bool HasSeen(ulong client, string playerId, TokenView token)
    {
        if (!seenBy.TryGetValue(playerId, out HashSet<string> seen)) seenBy[playerId] = seen = new HashSet<string>();
        if (token.Network.IsSpawned && token.Network.NetworkObject.IsNetworkVisibleTo(client)) seen.Add(token.Data.id);
        return seen.Contains(token.Data.id);
    }

    int Roll(DiceFormula formula)
    {
        ushort[] dice = DiceRoll.Throw(formula, sides => random.Next(1, sides + 1));
        return InitiativeRules.Limit(new DiceRoll(formula, dice).Total);
    }

    [Rpc(SendTo.Server)]
    void AskRpc(RpcParams rpcParams = default)
    {
        sent[rpcParams.Receive.SenderClientId] = null;
        visibility.MarkDirty();
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void ShowRpc(InitiativeState state, RpcParams rpcParams) => Show(state);

    void Show(InitiativeState state)
    {
        if (state.Equals(Shown)) return;
        Shown = state;
        tokens.SetActing(state.TurnId);
        Changed?.Invoke();
    }

    void Forget(ulong client) => sent.Remove(client);
}
