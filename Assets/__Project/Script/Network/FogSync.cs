using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class FogSync : NetworkBehaviour
{
    [SerializeField] MapFog fog;
    [SerializeField] TokenManager tokens;
    [SerializeField] TokenVisibility visibility;

    readonly SceneStates<FogPaintState> scenes = new SceneStates<FogPaintState>();

    void OnEnable()
    {
        fog.Committed += OnCommitted;
        visibility.Checked += OnVisibilityChecked;
    }

    void OnDisable()
    {
        fog.Committed -= OnCommitted;
        visibility.Checked -= OnVisibilityChecked;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer) NetworkManager.OnClientDisconnectCallback += scenes.Forget;
        else AskVisionRpc();
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            NetworkManager.OnClientDisconnectCallback -= scenes.Forget;
            scenes.ForgetAll();
            return;
        }

        fog.ApplyRemote(TimeOfDay.Day, Array.Empty<byte>());
    }

    void OnCommitted()
    {
        if (fog.Preparing || !tokens.CanManageTokens) return;
        scenes.Set(tokens.ScreenSceneId, ReadScreen());
    }

    FogPaintState ReadScreen()
    {
        var packed = new byte[fog.PackedLength];
        if (!fog.PackPainted(packed)) packed = Array.Empty<byte>();
        return new FogPaintState { Time = (byte)fog.TimeOfDay, Packed = packed };
    }

    void OnVisibilityChecked()
    {
        if (tokens.IsInPlay(tokens.ScreenSceneId) && !scenes.Has(tokens.ScreenSceneId))
            scenes.Set(tokens.ScreenSceneId, ReadScreen());
        scenes.KeepOnly(tokens.IsInPlay);

        if (!IsSpawned || !IsServer) return;

        IReadOnlyList<ulong> clients = NetworkManager.ConnectedClientsIds;
        for (int i = 0; i < clients.Count; i++)
            if (scenes.TryTakeUnsent(clients[i], visibility.SceneOf(clients[i]), out FogPaintState scene))
                ShowVisionRpc(scene, RpcTarget.Single(clients[i], RpcTargetUse.Temp));
    }

    [Rpc(SendTo.Server)]
    void AskVisionRpc(RpcParams rpcParams = default)
    {
        scenes.Ask(rpcParams.Receive.SenderClientId);
        visibility.MarkDirty();
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void ShowVisionRpc(FogPaintState scene, RpcParams rpcParams) => fog.ApplyRemote((TimeOfDay)scene.Time, scene.Packed);
}
