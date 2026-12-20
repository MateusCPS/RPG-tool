using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class ImageService : NetworkBehaviour
{
    [SerializeField] int chunkSize = 4 * 1024;
    [SerializeField] float retrySeconds = 3f;
    [SerializeField] int chunksInFlight = 8;
    [SerializeField] int chunksInFlightWeb = 4;
    [SerializeField] int maxChunksPerRequest = 16;
    [SerializeField] bool logTransfers;
    [SerializeField] int decodesPerFrame = 1;

    class Download
    {
        public byte[] Buffer;
        public int Recieved;
        public ChunkWindow Window;
        public float StartTime;
        public float LastActivity;
        public bool Local;
        public bool Ready;
        public bool Quiet;
        public readonly List<Action<Texture2D>> Callbacks = new List<Action<Texture2D>>();
    }

    readonly Dictionary<string, byte[]> served = new Dictionary<string, byte[]>();
    readonly Dictionary<string, Texture2D> recieved = new Dictionary<string, Texture2D>();
    readonly Dictionary<string, Download> downloads = new Dictionary<string, Download>();
    readonly Queue<string> decodeQueue = new Queue<string>();
    readonly List<string> remoteHashes = new List<string>();

    public event Action<float> DownloadProgress;

    int WindowSize => Application.platform == RuntimePlatform.WebGLPlayer ? chunksInFlightWeb : chunksInFlight;

    void Update()
    {
        DecodeNext();
        if (IsServer || !IsSpawned || downloads.Count == 0) return;

        float now = Time.unscaledTime;
        foreach (KeyValuePair<string, Download> pair in downloads)
        {
            Download download = pair.Value;
            if (download.Local || download.Ready) continue;
            if (now - download.LastActivity < retrySeconds) continue;

            download.LastActivity = now;
            if (download.Window == null)
            {
                RequestChunksRpc(pair.Key, 0, 1);
                continue;
            }

            download.Window.Restart();
            Pump(pair.Key, download);
        }
    }

    public static string HashOf(byte[] bytes) => Hash128.Compute(bytes).ToString();

    public string Register(byte[] bytes)
    {
        string hash = HashOf(bytes);
        served[hash] = bytes;
        return hash;
    }

    public void Unregister(string hash) => served.Remove(hash);

    public bool TryGetBytes(string hash, out byte[] bytes) => served.TryGetValue(hash, out bytes);

    public void Get(string hash, Action<Texture2D> onReady, bool showProgress = true)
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

        if (served.TryGetValue(hash, out byte[] local))
        {
            var localDownload = new Download { Buffer = local, Local = true, Ready = true };
            localDownload.Callbacks.Add(onReady);
            downloads[hash] = localDownload;
            decodeQueue.Enqueue(hash);
            return;
        }

        float now = Time.unscaledTime;
        var download = new Download { StartTime = now, LastActivity = now, Quiet = !showProgress };
        download.Callbacks.Add(onReady);
        downloads[hash] = download;
        RequestChunksRpc(hash, 0, 1);
    }

    public void Release(string hash)
    {
        if (recieved.Remove(hash, out Texture2D texture)) Destroy(texture);
        if (downloads.Remove(hash)) ReportProgress();
    }

    [Rpc(SendTo.Server)]
    void RequestChunksRpc(string hash, int first, int count, RpcParams rpcParams = default)
    {
        if (!served.TryGetValue(hash, out byte[] bytes)) return;
        if (first < 0 || count < 1) return;

        count = Mathf.Min(count, maxChunksPerRequest);
        ulong sender = rpcParams.Receive.SenderClientId;

        for (int i = 0; i < count; i++)
        {
            long offset = ((long)first + i) * chunkSize;
            if (offset >= bytes.Length) break;

            int length = Mathf.Min(chunkSize, bytes.Length - (int)offset);
            byte[] chunk = new byte[length];
            Buffer.BlockCopy(bytes, (int)offset, chunk, 0, length);
            RecieveChunkRpc(hash, first + i, bytes.Length, chunk, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void RecieveChunkRpc(string hash, int index, int totalLength, byte[] chunk, RpcParams rpcParams)
    {
        if (!downloads.TryGetValue(hash, out Download download) || download.Local || download.Ready) return;

        if (download.Window == null)
        {
            if (index != 0 || chunk.Length == 0 || chunk.Length > totalLength) return;
            download.Window = new ChunkWindow(totalLength, chunk.Length);
            download.Buffer = new byte[totalLength];
        }

        if (totalLength != download.Buffer.Length) return;

        if (download.Window.MarkReceived(index, chunk.Length))
        {
            Buffer.BlockCopy(chunk, 0, download.Buffer, download.Window.OffsetOf(index), chunk.Length);
            download.Recieved += chunk.Length;
            download.LastActivity = Time.unscaledTime;
            ReportProgress();
        }

        if (download.Window.IsComplete)
        {
            Complete(hash, download);
            return;
        }

        Pump(hash, download);
    }

    void Pump(string hash, Download download)
    {
        if (download.Window.TryTakeRange(WindowSize, out int first, out int count))
            RequestChunksRpc(hash, first, count);
    }

    void Complete(string hash, Download download)
    {
        download.Ready = true;
        if (logTransfers) LogTransfer(hash, download);
        decodeQueue.Enqueue(hash);
    }

    void DecodeNext()
    {
        int opened = 0;
        while (opened < decodesPerFrame && decodeQueue.Count > 0)
        {
            string hash = decodeQueue.Dequeue();
            if (!downloads.TryGetValue(hash, out Download download) || !download.Ready) continue;

            downloads.Remove(hash);
            Texture2D texture = Decode(hash, download.Buffer);
            if (texture != null) recieved[hash] = texture;
            foreach (Action<Texture2D> callback in download.Callbacks) callback(texture);
            if (!download.Local) ReportProgress();
            opened++;
        }
    }

    void ReportProgress()
    {
        bool anyRemote = false;
        long total = 0;
        long done = 0;
        foreach (Download download in downloads.Values)
        {
            if (download.Local || download.Quiet) continue;
            anyRemote = true;
            if (download.Buffer == null) continue;
            total += download.Buffer.Length;
            done += download.Recieved;
        }

        if (!anyRemote) DownloadProgress?.Invoke(1f);
        else DownloadProgress?.Invoke(total > 0 ? (float)done / total : 0f);
    }

    void LogTransfer(string hash, Download download)
    {
        float seconds = Mathf.Max(0.001f, Time.unscaledTime - download.StartTime);
        float kilobytes = download.Buffer.Length / 1024f;
        Debug.Log($"Imagem {hash.Substring(0, 8)}: {kilobytes:0} KB em {seconds:0.00} s ({kilobytes / seconds:0} KB/s, janela de {WindowSize})");
    }

    public override void OnNetworkDespawn()
    {
        remoteHashes.Clear();
        foreach (KeyValuePair<string, Download> pair in downloads)
            if (!pair.Value.Local) remoteHashes.Add(pair.Key);

        for (int i = 0; i < remoteHashes.Count; i++) downloads.Remove(remoteHashes[i]);
        if (remoteHashes.Count > 0) DownloadProgress?.Invoke(1f);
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
        if (!texture.LoadImage(bytes, true))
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
