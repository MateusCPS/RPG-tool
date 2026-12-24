using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class MapTiles : MonoBehaviour
{
    [SerializeField] MapBoard map;
    [SerializeField] ImageService images;
    [SerializeField] Camera cam;
    [SerializeField] int tileSize = 1024;
    [SerializeField] int jpgQuality = 85;
    [SerializeField] int loadMargin = 1;
    [SerializeField] int keepMargin = 2;
    [SerializeField] float minScreenPixels = 0.5f;
    [SerializeField] float height = 0.005f;
    [SerializeField] int maxLoading = 4;

    class Tile
    {
        public GameObject Object;
        public Material Material;
        public string Hash;
        public bool Loading;
    }

    readonly Dictionary<int, Tile> shown = new Dictionary<int, Tile>();
    readonly Stack<Tile> pool = new Stack<Tile>();
    readonly List<int> visible = new List<int>();
    readonly List<int> wanted = new List<int>();
    readonly List<int> kept = new List<int>();
    readonly List<int> toRelease = new List<int>();

    MapTileLayout layout;
    string[] hashes;
    Texture2D source;
    Texture2D cutBuffer;
    int nextToCut;
    int generation;
    string mapHash = "";
    readonly Dictionary<string, string[]> ready = new Dictionary<string, string[]>();
    readonly List<string> toForget = new List<string>();
    Mesh quadMesh;
    Material template;

    public event Action TilesReady;
    public int TileSize => tileSize;
    public bool TryGetReady(string hash, out string[] tileHashes) => ready.TryGetValue(hash, out tileHashes);

    void Awake()
    {
        quadMesh = map.GetComponent<MeshFilter>().sharedMesh;
        template = map.GetComponent<MeshRenderer>().sharedMaterial;
    }

    void OnEnable()
    {
        map.MapChanged += OnMapChanged;
        map.CalibrationChanged += OnCalibrationChanged;
    }

    void OnDisable()
    {
        map.MapChanged -= OnMapChanged;
        map.CalibrationChanged -= OnCalibrationChanged;
    }

    void OnDestroy()
    {
        Clear();
        while (pool.Count > 0)
        {
            Tile tile = pool.Pop();
            Destroy(tile.Material);
            Destroy(tile.Object);
        }
    }

    void Update()
    {
        if (layout == null) return;
        if (source != null) CutNext();
        Stream();
    }

    void OnMapChanged()
    {
        Clear();
        if (!map.TryTakeSource(out Texture2D taken)) return;

        mapHash = map.ImageHash;
        layout = new MapTileLayout(taken.width, taken.height, tileSize);
        if (ready.TryGetValue(mapHash, out hashes))
        {
            Destroy(taken);
            return;
        }

        source = taken;
        source.filterMode = FilterMode.Point;
        hashes = new string[layout.Count];
        cutBuffer = new Texture2D(tileSize, tileSize, TextureFormat.RGBA32, false);
        nextToCut = 0;
    }

    public void FinishCutting()
    {
        while (source != null) CutNext();
    }

    public void KeepOnly(HashSet<string> mapsInPlay)
    {
        toForget.Clear();
        foreach (string hash in ready.Keys)
            if (hash != mapHash && !mapsInPlay.Contains(hash)) toForget.Add(hash);

        foreach (string hash in toForget)
        {
            ready.Remove(hash, out string[] tileHashes);
            Unregister(tileHashes);
        }
    }

    void Unregister(string[] tileHashes)
    {
        foreach (string hash in tileHashes)
            if (!string.IsNullOrEmpty(hash) && !IsNeeded(hash)) images.Unregister(hash);
    }

    bool IsNeeded(string tileHash)
    {
        if (hashes != null && Array.IndexOf(hashes, tileHash) >= 0) return true;
        foreach (string[] tileHashes in ready.Values)
            if (Array.IndexOf(tileHashes, tileHash) >= 0) return true;
        return false;
    }

    public void UseRemote(int imageWidth, int imageHeight, int size, string[] tileHashes)
    {
        Clear();
        if (imageWidth <= 0 || imageHeight <= 0 || size <= 0) return;

        var remoteLayout = new MapTileLayout(imageWidth, imageHeight, size);
        if (tileHashes.Length != remoteLayout.Count)
        {
            Debug.LogError($"Lista de ladrilhos com {tileHashes.Length} itens; o mapa precisa de {remoteLayout.Count}.");
            return;
        }

        layout = remoteLayout;
        hashes = tileHashes;
    }

    void OnCalibrationChanged()
    {
        foreach (KeyValuePair<int, Tile> pair in shown) Place(pair.Value, pair.Key);
    }

    void CutNext()
    {
        byte[] bytes = MapTileCutter.Cut(source, layout, nextToCut, cutBuffer, jpgQuality);
        hashes[nextToCut] = images.Register(bytes);
        nextToCut++;
        if (nextToCut < layout.Count) return;

        Destroy(source);
        source = null;
        Destroy(cutBuffer);
        cutBuffer = null;
        ready[mapHash] = hashes;
        TilesReady?.Invoke();
    }

    void Stream()
    {
        if (!UsesTiles())
        {
            ReleaseAll();
            return;
        }

        GetView(out float minX, out float minY, out float maxX, out float maxY);
        layout.CollectVisible(minX, minY, maxX, maxY, keepMargin, kept);
        layout.CollectVisible(minX, minY, maxX, maxY, loadMargin, wanted);
        layout.CollectVisible(minX, minY, maxX, maxY, 0, visible);

        toRelease.Clear();
        foreach (int index in shown.Keys)
            if (!kept.Contains(index)) toRelease.Add(index);
        for (int i = 0; i < toRelease.Count; i++) Release(toRelease[i]);

        int loading = CountLoading();
        loading = ShowFrom(visible, loading);
        ShowFrom(wanted, loading);
    }

    int ShowFrom(List<int> indices, int loading)
    {
        for (int i = 0; i < indices.Count && loading < maxLoading; i++)
        {
            int index = indices[i];
            if (shown.ContainsKey(index) || string.IsNullOrEmpty(hashes[index])) continue;
            Show(index);
            loading++;
        }
        return loading;
    }

    int CountLoading()
    {
        int count = 0;
        foreach (Tile tile in shown.Values)
            if (tile.Loading) count++;
        return count;
    }

    bool UsesTiles()
    {
        float metersPerImagePixel = map.SizeInMeters.x / layout.ImageWidth;
        float screenPixelsPerMeter = cam.pixelHeight / (2f * cam.orthographicSize);
        return MapTileLayout.ShouldUseTiles(screenPixelsPerMeter * metersPerImagePixel, minScreenPixels);
    }

    void GetView(out float minX, out float minY, out float maxX, out float maxY)
    {
        Vector3 center = cam.transform.position;
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector2 size = map.SizeInMeters;
        float pixelsPerMeter = layout.ImageWidth / size.x;

        minX = (center.x - halfWidth + size.x / 2f) * pixelsPerMeter;
        maxX = (center.x + halfWidth + size.x / 2f) * pixelsPerMeter;
        minY = (center.z - halfHeight + size.y / 2f) * pixelsPerMeter;
        maxY = (center.z + halfHeight + size.y / 2f) * pixelsPerMeter;
    }

    void Show(int index)
    {
        Tile tile = pool.Count > 0 ? pool.Pop() : CreateTile();
        tile.Hash = hashes[index];
        tile.Loading = true;
        Place(tile, index);
        shown[index] = tile;

        int requestGeneration = generation;
        images.Get(tile.Hash, texture => OnTileTexture(index, tile, requestGeneration, texture), false);
    }

    void OnTileTexture(int index, Tile tile, int requestGeneration, Texture2D texture)
    {
        if (requestGeneration != generation) return;
        if (!shown.TryGetValue(index, out Tile current) || current != tile) return;

        tile.Loading = false;
        if (texture == null) return;

        texture.wrapMode = TextureWrapMode.Clamp;
        tile.Material.mainTexture = texture;
        tile.Object.SetActive(true);
    }

    void Release(int index)
    {
        if (!shown.Remove(index, out Tile tile)) return;

        if (!IsShown(tile.Hash)) images.Release(tile.Hash);
        tile.Material.mainTexture = null;
        tile.Object.SetActive(false);
        tile.Hash = null;
        tile.Loading = false;
        pool.Push(tile);
    }

    bool IsShown(string hash)
    {
        foreach (Tile other in shown.Values)
            if (other.Hash == hash) return true;
        return false;
    }

    void ReleaseAll()
    {
        if (shown.Count == 0) return;
        toRelease.Clear();
        foreach (int index in shown.Keys) toRelease.Add(index);
        for (int i = 0; i < toRelease.Count; i++) Release(toRelease[i]);
    }

    void Place(Tile tile, int index)
    {
        layout.GetRect(index, out int x, out int y, out int width, out int heightPixels);
        Vector2 size = map.SizeInMeters;
        float metersPerPixel = size.x / layout.ImageWidth;

        Vector3 position = new Vector3(
            (x + width / 2f) * metersPerPixel - size.x / 2f,
            height,
            (y + heightPixels / 2f) * metersPerPixel - size.y / 2f);

        tile.Object.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, 0f, 0f));
        tile.Object.transform.localScale = new Vector3(width * metersPerPixel, heightPixels * metersPerPixel, 1f);
    }

    Tile CreateTile()
    {
        var tileObject = new GameObject("Ladrilho");
        tileObject.transform.SetParent(transform, false);
        tileObject.AddComponent<MeshFilter>().sharedMesh = quadMesh;

        var tileRenderer = tileObject.AddComponent<MeshRenderer>();
        var material = new Material(template);
        tileRenderer.sharedMaterial = material;
        tileRenderer.shadowCastingMode = ShadowCastingMode.Off;
        tileRenderer.receiveShadows = false;

        tileObject.SetActive(false);
        return new Tile { Object = tileObject, Material = material };
    }

    public void Clear()
    {
        generation++;
        ReleaseAll();

        string[] unfinished = source != null ? hashes : null;
        if (source != null) Destroy(source);
        if (cutBuffer != null) Destroy(cutBuffer);
        source = null;
        cutBuffer = null;
        layout = null;
        hashes = null;
        mapHash = "";
        if (unfinished != null) Unregister(unfinished);
    }
}
