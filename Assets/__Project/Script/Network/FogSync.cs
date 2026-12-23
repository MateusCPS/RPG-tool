using System;
using Unity.Netcode;
using UnityEngine;

public class FogSync : NetworkBehaviour
{
    [SerializeField] MapFog fog;

    readonly NetworkVariable<FogPaintState> state = new NetworkVariable<FogPaintState>(new FogPaintState());
    FogPaintState inPlay = new FogPaintState();

    void OnEnable() => fog.Committed += OnCommitted;
    void OnDisable() => fog.Committed -= OnCommitted;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            OnCommitted();
            state.Value = inPlay;
            return;
        }

        state.OnValueChanged += OnStateChanged;
        Apply(state.Value);
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer) return;

        state.OnValueChanged -= OnStateChanged;
        fog.ApplyRemote(TimeOfDay.Day, Array.Empty<byte>());
    }

    void OnStateChanged(FogPaintState previous, FogPaintState current) => Apply(current);

    void Apply(FogPaintState current)
    {
        if (current == null) return;
        fog.ApplyRemote((TimeOfDay)current.Time, current.Packed);
    }

    void OnCommitted()
    {
        if (fog.Preparing) return;

        var packed = new byte[fog.PackedLength];
        if (!fog.PackPainted(packed)) packed = Array.Empty<byte>();
        inPlay = new FogPaintState { Time = (byte)fog.TimeOfDay, Packed = packed };
        if (IsSpawned && IsServer) state.Value = inPlay;
    }
}
