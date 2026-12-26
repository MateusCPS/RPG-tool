using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public partial class SheetSync : NetworkBehaviour
{
    const int MaxMessageBytes = 60 * 1024;

    [SerializeField] TokenManager tokens;
    [SerializeField] TokenVisibility visibility;
    [SerializeField] PlayerRoster roster;
    [SerializeField] SheetService sheets;

    readonly Dictionary<ulong, Dictionary<string, SheetStamp>> sent = new Dictionary<ulong, Dictionary<string, SheetStamp>>();
    readonly Dictionary<string, CharacterSheet> mine = new Dictionary<string, CharacterSheet>();
    readonly List<string> leaving = new List<string>();

    public event Action Changed;

    void OnEnable() => visibility.Checked += OnVisibilityChecked;
    void OnDisable() => visibility.Checked -= OnVisibilityChecked;

    public override void OnNetworkSpawn()
    {
        if (IsServer) NetworkManager.OnClientDisconnectCallback += Forget;
        else AskRpc();
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            NetworkManager.OnClientDisconnectCallback -= Forget;
            sent.Clear();
        }
        mine.Clear();
        ClearOffers();
        Changed?.Invoke();
    }

    public CharacterSheet SheetOf(string tokenId)
    {
        if (tokens.CanManageTokens) return tokens.SheetOf(tokens.Find(tokenId));
        return mine.TryGetValue(tokenId, out CharacterSheet sheet) ? sheet : null;
    }

    public string TokenWithMySheet(string sheetId)
    {
        foreach (KeyValuePair<string, CharacterSheet> pair in mine)
            if (pair.Value.Id == sheetId) return pair.Key;
        return null;
    }

    public bool Save(string tokenId, CharacterSheet original, CharacterSheet edited, byte[] newPortrait)
    {
        if (tokens.CanManageTokens)
        {
            tokens.ChangeSheet(tokens.Find(tokenId), original, edited, newPortrait);
            return true;
        }

        byte[] before = SheetArchive.Write(original, null);
        byte[] after = SheetArchive.Write(edited, null);
        if (before.Length + after.Length > MaxMessageBytes)
        {
            sheets.Announce("A ficha ficou grande demais para mandar ao mestre. Encurte os textos.");
            return false;
        }

        ChangeRpc(tokenId, before, after);
        return true;
    }

    [Rpc(SendTo.Server)]
    void ChangeRpc(string tokenId, byte[] before, byte[] after, RpcParams rpcParams = default)
    {
        TokenView token = tokens.Find(tokenId);
        if (!CanUse(rpcParams.Receive.SenderClientId, token)) return;

        CharacterSheet original = Read(before)?.Sheet;
        CharacterSheet edited = Read(after)?.Sheet;
        if (original == null || edited == null) return;

        edited.Kind = original.Kind;
        edited.Size = original.Size;
        edited.Speed = original.Speed;
        tokens.ChangeSheet(token, original, edited, null);
    }

    void OnVisibilityChecked()
    {
        if (!IsSpawned || !IsServer) return;

        IReadOnlyList<ulong> clients = NetworkManager.ConnectedClientsIds;
        for (int i = 0; i < clients.Count; i++)
        {
            ulong client = clients[i];
            if (!sent.TryGetValue(client, out Dictionary<string, SheetStamp> stamps)) continue;

            HideOld(client, stamps);
            ShowNew(client, stamps, tokens.Tokens);
            foreach (SceneInPlay scene in tokens.OffScreen) ShowNew(client, stamps, scene.Tokens);
        }
    }

    void HideOld(ulong client, Dictionary<string, SheetStamp> stamps)
    {
        leaving.Clear();
        foreach (string tokenId in stamps.Keys)
            if (!CanUse(client, tokens.Find(tokenId))) leaving.Add(tokenId);

        foreach (string tokenId in leaving)
        {
            stamps.Remove(tokenId);
            HideRpc(tokenId, RpcTarget.Single(client, RpcTargetUse.Temp));
        }
    }

    void ShowNew(ulong client, Dictionary<string, SheetStamp> stamps, IReadOnlyList<TokenView> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            TokenView token = list[i];
            if (!CanUse(client, token)) continue;

            CharacterSheet sheet = tokens.SheetOf(token);
            var stamp = new SheetStamp(sheet);
            if (stamps.TryGetValue(token.Data.id, out SheetStamp last) && last.Equals(stamp)) continue;

            stamps[token.Data.id] = stamp;
            byte[] data = SheetArchive.Write(SheetLink.Unlinked(sheet), null);
            if (data.Length <= MaxMessageBytes) ShowRpc(token.Data.id, data, RpcTarget.Single(client, RpcTargetUse.Temp));
            else sheets.Announce($"A ficha de {sheet.Name} é grande demais para mandar ao jogador. Encurte os textos.");
        }
    }

    bool CanUse(ulong client, TokenView token)
    {
        CharacterSheet sheet = tokens.SheetOf(token);
        if (sheet == null || !roster.TryGetPlayerId(client, out string playerId)) return false;
        if (tokens.OffScreenSceneOf(token) == null && !tokens.IsInPlay(tokens.ScreenSceneId)) return false;

        return PermissionRules.CanUseSheet(TableRole.Player, playerId, token.Data.ownerId, token.Data.hidden, sheet.Kind == SheetKind.Character);
    }

    [Rpc(SendTo.Server)]
    void AskRpc(RpcParams rpcParams = default)
    {
        sent[rpcParams.Receive.SenderClientId] = new Dictionary<string, SheetStamp>();
        visibility.MarkDirty();
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void ShowRpc(string tokenId, byte[] data, RpcParams rpcParams)
    {
        CharacterSheet sheet = Read(data)?.Sheet;
        if (sheet == null) return;

        bool isNew = !mine.ContainsKey(tokenId);
        mine[tokenId] = sheet;
        sheets.FollowTable(sheet, tokenId);
        if (isNew && sheets.DiffersFromTable(sheet, tokenId))
            sheets.Announce($"A sua cópia de \"{sheet.Name}\" é diferente da que está na mesa. Abra a ficha para escolher.");
        Changed?.Invoke();
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void HideRpc(string tokenId, RpcParams rpcParams)
    {
        if (mine.Remove(tokenId)) Changed?.Invoke();
    }

    static SheetContents Read(byte[] data)
    {
        try
        {
            return SheetArchive.Read(data);
        }
        catch (Exception e) when (e is SaveCorruptException || e is SaveTooNewException)
        {
            Debug.LogWarning($"Ficha recebida que não dá para ler: {e.Message}");
            return null;
        }
    }

    void Forget(ulong client)
    {
        sent.Remove(client);
        RemoveOffer(client);
    }
}
