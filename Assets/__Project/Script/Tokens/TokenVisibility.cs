using System;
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

    public event Action Checked;

    void OnEnable()
    {
        tokens.TokenChanged += OnTokenChanged;
        tokens.TokenListChanged += MarkDirty;
        fog.Committed += MarkDirty;
        map.MapChanged += MarkDirty;
        map.CalibrationChanged += MarkDirty;
        map.PreparingChanged += MarkDirty;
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
        map.PreparingChanged -= MarkDirty;
        roster.Changed -= MarkDirty;
    }

    void OnTokenChanged(TokenView token) => dirty = true;

    public void MarkDirty() => dirty = true;

    void LateUpdate()
    {
        if (!dirty) return;
        dirty = false;
        if (network.IsServer) Refresh();
        Checked?.Invoke();
    }

    void Refresh()
    {
        IReadOnlyList<ulong> clients = network.ConnectedClientsIds;
        for (int c = 0; c < clients.Count; c++)
        {
            ulong clientId = clients[c];
            if (clientId == NetworkManager.ServerClientId) continue;

            string seen = SceneOf(clientId);
            Refresh(tokens.Tokens, null, clientId, seen);
            for (int i = 0; i < tokens.OffScreen.Count; i++)
                Refresh(tokens.OffScreen[i].Tokens, tokens.OffScreen[i], clientId, seen);
        }
    }

    void Refresh(IReadOnlyList<TokenView> list, SceneInPlay scene, ulong clientId, string seen)
    {
        for (int t = 0; t < list.Count; t++)
        {
            TokenView token = list[t];
            if (token.Network.IsSpawned) token.Network.SetVisibleTo(clientId, CanSee(token, scene, clientId, seen));
        }
    }

    public string SceneOf(ulong clientId)
    {
        if (!roster.TryGetPlayerId(clientId, out string playerId)) return null;

        string found = tokens.MainSceneId;
        if (string.IsNullOrEmpty(playerId)) return found;

        int last = -1;
        if (tokens.IsInPlay(tokens.ScreenSceneId)) LookIn(tokens.Tokens, tokens.ScreenSceneId, playerId, ref found, ref last);
        for (int i = 0; i < tokens.OffScreen.Count; i++)
            LookIn(tokens.OffScreen[i].Tokens, tokens.OffScreen[i].Id, playerId, ref found, ref last);
        return found;
    }

    void LookIn(IReadOnlyList<TokenView> list, string sceneId, string playerId, ref string found, ref int last)
    {
        for (int i = 0; i < list.Count; i++)
        {
            TokenData data = list[i].Data;
            if (data.ownerId != playerId || data.arrival < last) continue;
            found = data.arrival > last || sceneId == found ? sceneId : tokens.MainSceneId;
            last = data.arrival;
        }
    }

    public bool CanSee(TokenView token, ulong clientId) =>
        CanSee(token, tokens.OffScreenSceneOf(token), clientId, SceneOf(clientId));

    bool CanSee(TokenView token, SceneInPlay scene, ulong clientId, string seen)
    {
        TableRole role = clientId == NetworkManager.ServerClientId ? TableRole.Master : TableRole.Player;
        TokenData target = token.Data;
        if (!PermissionRules.CanSeeToken(role, target.hidden)) return false;
        if (role == TableRole.Master) return true;

        string sceneId = scene != null ? scene.Id : tokens.ScreenSceneId;
        if (sceneId != seen) return false;

        if (!roster.TryGetPlayerId(clientId, out string playerId) || string.IsNullOrEmpty(playerId)) return false;
        if (target.ownerId == playerId) return true;

        IReadOnlyList<TokenView> list = scene != null ? scene.Tokens : tokens.Tokens;
        for (int i = 0; i < list.Count; i++)
        {
            TokenData viewer = list[i].Data;
            if (viewer == target || viewer.hidden || viewer.ownerId != playerId) continue;
            if (SeesToken(viewer, target, scene)) return true;
        }
        return false;
    }

    bool SeesToken(TokenData viewer, TokenData target, SceneInPlay scene)
    {
        float edge = target.size * (scene != null ? scene.Area.CellSize : map.CellSize) * edgeFactor;
        return Sees(viewer, target.x, target.z, scene)
            || Sees(viewer, target.x + edge, target.z, scene)
            || Sees(viewer, target.x - edge, target.z, scene)
            || Sees(viewer, target.x, target.z + edge, scene)
            || Sees(viewer, target.x, target.z - edge, scene);
    }

    bool Sees(TokenData viewer, float x, float z, SceneInPlay scene) =>
        scene != null ? scene.Vision.Sees(viewer, x, z) : fog.Sees(viewer, x, z);
}
