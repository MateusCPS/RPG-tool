using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class ImageService : NetworkBehaviour
{
    [SerializeField] int chunkSize = 4 * 1024;
    [SerializeField] float retrySeconds = 3f;

    class Download
    {
        public byte[] Buffer;
        public int Recieved;
        public float LastActivity;
        public readonly List<Action<Texture2D>> Callbacks = new List<Action<Texture2D>>();
    }

    readonly Dictionary<string, byte[]> served = new Dictionary<string, byte[]>();
    readonly Dictionary<string, Texture2D> recieved = new Dictionary<string, Texture2D>();
    readonly Dictionary<string, Download> downloads = new Dictionary<string, Download>();

    public event Action<float> DownloadProgress;

    void Update()
    {
        if (IsServer || !IsSpawned || downloads.Count == 0) return;

        float now = Time.unscaledTime;
        foreach (KeyValuePair<string, Download> pair in downloads)
        {
            Download download = pair.Value;
            if (now - download.LastActivity < retrySeconds) continue;

            download.LastActivity = now;
            RequestChunkRpc(pair.Key, download.Recieved);
        }
    }

    public string Register(byte[] bytes)
    {
        string hash = Hash128.Compute(bytes).ToString();
        served[hash] = bytes;
        return hash;
    }

    public bool TryGetBytes(string hash, out byte[] bytes) => served.TryGetValue(hash, out bytes);

    public void Get(string hash, Action<Texture2D> onReady)
    {
        if (recieved.TryGetValue(hash, out Texture2D cached))
        {
            onReady(cached);
            return;
        }

        if (downloads.TryGetValue(hash, out Download pending))
        {
            pending.Callbacks.Add(onReady);
            return;
        }

        var download = new Download { LastActivity = Time.unscaledTime };
        download.Callbacks.Add(onReady);
        downloads[hash] = download;
        RequestChunkRpc(hash, 0);
    }

    [Rpc(SendTo.Server)]
    void RequestChunkRpc(string hash, int offset, RpcParams rpcParams = default)
    {
        if (!served.TryGetValue(hash, out byte[] bytes)) return;
        if (offset < 0 || offset >= bytes.Length) return;

        int length = Mathf.Min(chunkSize, bytes.Length - offset);
        byte[] chunk = new byte[length];
        Buffer.BlockCopy(bytes, offset, chunk, 0, length);
        RecieveChunkRpc(hash, offset, bytes.Length, chunk,
            RpcTarget.Single(rpcParams.Receive.SenderClientId, RpcTargetUse.Temp));
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void RecieveChunkRpc(string hash, int offset, int totalLength, byte[] chunk, RpcParams rpcParams)
    {
        if (!downloads.TryGetValue(hash, out Download download)) return;

        if (offset != download.Recieved) return;
        if (download.Buffer == null) download.Buffer = new byte[totalLength];
        if (download.Buffer.Length != totalLength || offset + chunk.Length > totalLength) return;

        Buffer.BlockCopy(chunk, 0, download.Buffer, offset, chunk.Length);
        download.Recieved += chunk.Length;
        download.LastActivity = Time.unscaledTime;
        DownloadProgress?.Invoke((float)download.Recieved / totalLength);

        if (download.Recieved < totalLength)
        {
            RequestChunkRpc(hash, download.Recieved);
            return;
        }

        downloads.Remove(hash);
        Texture2D texture = Decode(hash, download.Buffer);
        if (texture != null) recieved[hash] = texture;
        foreach (Action<Texture2D> callback in download.Callbacks) callback(texture);
    }

    public override void OnNetworkDespawn()
    {
        bool hadPending = downloads.Count > 0;
        downloads.Clear();
        if (hadPending) DownloadProgress?.Invoke(1f);
        base.OnNetworkDespawn();
    }

    static Texture2D Decode(string hash, byte[] bytes)
    {
        if (Hash128.Compute(bytes).ToString() != hash)
        {
            Debug.LogError($"Imagem recebida não confere com o hash {hash}.");
            return null;
        }

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
        if (!texture.LoadImage(bytes))
        {
            Destroy(texture);
            return null;
        }

        texture.anisoLevel = 4;
        return texture;
    }

    public override void OnDestroy()
    {
        foreach (Texture2D texture in recieved.Values) Destroy(texture);
        base.OnDestroy();
    }
}
