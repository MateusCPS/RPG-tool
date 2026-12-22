using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class TokenVisibility : MonoBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] MapFog fog;
    [SerializeField] MapBoard map;
    [SerializeField] PlayerRoster roster;
    [SerializeField] NetworkManager network;
    [Tooltip("Pontos conferidos na borda do token, em fração do tamanho: o token que aparece só pela beirada também é visto.")]
    [SerializeField, Range(0f, 0.5f)] float edgeFactor = 0.45f;

    bool dirty = true;

    void OnEnable()
    {
        tokens.TokenChanged += OnTokenChanged;
        tokens.TokenListChanged += MarkDirty;
        fog.Committed += MarkDirty;
        map.MapChanged += MarkDirty;
        map.CalibrationChanged += MarkDirty;
        roster.Changed += MarkDirty;
        dirty = true;
    }

    void OnDisable()
    {
        tokens.TokenChanged -= OnTokenChanged;
        tokens.TokenListChanged -= MarkDirty;
        fog.Committed -= MarkDirty;
        map.MapChanged -= MarkDirty;
        map.CalibrationChanged -= MarkDirty;
        roster.Changed -= MarkDirty;
    }

    void OnTokenChanged(TokenView token) => dirty = true;

    void MarkDirty() => dirty = true;

    void LateUpdate()
    {
        if (!dirty) return;
        dirty = false;
        if (network.IsServer) Refresh();
    }

    void Refresh()
    {
        IReadOnlyList<ulong> clients = network.ConnectedClientsIds;
        IReadOnlyList<TokenView> list = tokens.Tokens;
        for (int t = 0; t < list.Count; t++)
        {
            TokenView token = list[t];
            if (!token.Network.IsSpawned) continue;

            for (int c = 0; c < clients.Count; c++)
            {
                ulong clientId = clients[c];
                if (clientId == NetworkManager.ServerClientId) continue;
                token.Network.SetVisibleTo(clientId, CanSee(token, clientId));
            }
        }
    }

    public bool CanSee(TokenView token, ulong clientId)
    {
        TableRole role = clientId == NetworkManager.ServerClientId ? TableRole.Master : TableRole.Player;
        TokenData target = token.Data;
        if (!PermissionRules.CanSeeToken(role, target.hidden)) return false;
        if (role == TableRole.Master) return true;

        if (!roster.TryGetPlayerId(clientId, out string playerId) || string.IsNullOrEmpty(playerId)) return false;
        if (target.ownerId == playerId) return true;

        IReadOnlyList<TokenView> list = tokens.Tokens;
        for (int i = 0; i < list.Count; i++)
        {
            TokenData viewer = list[i].Data;
            if (viewer == target || viewer.hidden || viewer.ownerId != playerId) continue;
            if (SeesToken(viewer, target)) return true;
        }
        return false;
    }

    bool SeesToken(TokenData viewer, TokenData target)
    {
        float edge = target.size * map.CellSize * edgeFactor;
        return fog.Sees(viewer, target.x, target.z)
            || fog.Sees(viewer, target.x + edge, target.z)
            || fog.Sees(viewer, target.x - edge, target.z)
            || fog.Sees(viewer, target.x, target.z + edge)
            || fog.Sees(viewer, target.x, target.z - edge);
    }
}
