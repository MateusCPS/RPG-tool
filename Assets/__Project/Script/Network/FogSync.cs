using System;
using Unity.Netcode;
using UnityEngine;

public class FogSync : NetworkBehaviour
{
    [SerializeField] MapFog fog;

    readonly NetworkVariable<FogPaintState> state = new NetworkVariable<FogPaintState>(new FogPaintState());

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            fog.Committed += Publish;
            Publish();
            return;
        }

        state.OnValueChanged += OnStateChanged;
        Apply(state.Value);
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            fog.Committed -= Publish;
            return;
        }

        state.OnValueChanged -= OnStateChanged;
        fog.ApplyRemote(FogMode.Open, Array.Empty<byte>());
    }

    void OnStateChanged(FogPaintState previous, FogPaintState current) => Apply(current);

    void Apply(FogPaintState current)
    {
        if (current == null) return;
        fog.ApplyRemote((FogMode)current.DefaultMode, current.Packed);
    }

    void Publish()
    {
        var packed = new byte[fog.PackedLength];
        if (!fog.PackPainted(packed)) packed = Array.Empty<byte>();
        state.Value = new FogPaintState { DefaultMode = (byte)fog.DefaultMode, Packed = packed };
    }
}
