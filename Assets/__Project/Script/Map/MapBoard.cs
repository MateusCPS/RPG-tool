using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;


[RequireComponent(typeof(MeshRenderer))]
public class MapBoard : MonoBehaviour
{
    [SerializeField] TableGrid grid;

    [Header("Imagem de teste (enquanto não há janela de abrir arquivo)")]
    [SerializeField] Texture2D testImage;
    [SerializeField] bool guessOnStart = true;

    [Header("Calibração da grade")]
    [SerializeField] float pixelsPerCell = 70f;           
    [SerializeField] Vector2 offsetPixels = Vector2.zero;  
    [SerializeField] float cellSize = 1.5f;               

    [Header("Tamanho do mapa")]
    [SerializeField] int maxImageSizeDesktop = 8192;
    [SerializeField] int maxImageSizeWeb = 4096;
    [SerializeField] int previewDivisor = 16;
    [SerializeField] int minPreviewSize = 64;
    [SerializeField] int maxPreviewSize = 1024;

    MeshRenderer meshRenderer;
    Material material;
    Texture2D image;
    Texture2D source;
    Vector2Int pixelSize;
    bool ownsImage;
    bool started;

    public Vector2 SizeInMeters { get; private set; }
    public byte[] ImageBytes { get; private set; }
    public string ImageHash { get; private set; } = "";
    public byte[] PreviewBytes { get; private set; }
    public Vector2Int PixelSize => pixelSize;
    public Texture Image => image;
    public event System.Action MapChanged; 
    public event System.Action CalibrationChanged; 
    public event System.Action PreparingChanged;

    public bool Preparing { get; private set; }

    public float PixelsPerCell => pixelsPerCell;
    public float CellSize => cellSize;
    public Vector2 OffsetPixels => offsetPixels;

    public int MaxImageSize => Application.platform == RuntimePlatform.WebGLPlayer || Application.isMobilePlatform
        ? maxImageSizeWeb
        : maxImageSizeDesktop;

    void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        material = meshRenderer.material;
    }

    void OnDestroy()
    {
        if (ownsImage) Destroy(image);
        DropSource();
        Destroy(material);
    }

    void Start()
    {
        started = true;
        if (testImage != null) SetImage(testImage, testImage.name, guessOnStart);
    }

    void OnValidate()
    {
        if (started && image != null) Apply();
    }

    public void SetImage(Texture2D texture, string fileName, bool guess = true)
    {
        ClearSource();
        Vector2Int size = new Vector2Int(texture.width, texture.height);
        SetImage(texture, fileName, guess, size, false, size);
    }

    public void SetPreview(Texture2D texture, Vector2Int fullSize)
    {
        ClearSource();
        if (fullSize.x <= 0 || fullSize.y <= 0) fullSize = new Vector2Int(texture.width, texture.height);
        SetImage(texture, "", false, fullSize, false, fullSize);
    }

    public void SetPreparing(bool value)
    {
        if (Preparing == value) return;
        Preparing = value;
        PreparingChanged?.Invoke();
    }

    public void ResetToDefault()
    {
        if (testImage != null) SetImage(testImage, testImage.name, guessOnStart);
    }

    public bool TryTakeSource(out Texture2D texture)
    {
        texture = source;
        source = null;
        return texture != null;
    }

    void SetImage(Texture2D texture, string fileName, bool guess, Vector2Int originalSize, bool owned, Vector2Int size)
    {
        UseTexture(texture, owned);
        pixelSize = size;

        if (guess)
        {
            float scale = (float)size.x / originalSize.x;
            pixelsPerCell = GuessPixelsPerCell(originalSize.x, originalSize.y, fileName) * scale;
            offsetPixels = Vector2.zero;
        }

        Apply();
        MapChanged?.Invoke();
    }

    void UseTexture(Texture2D texture, bool owned)
    {
        Texture2D previous = image;
        bool ownedPrevious = ownsImage;

        image = texture;
        ownsImage = owned;
        image.wrapMode = TextureWrapMode.Clamp;
        material.mainTexture = image;

        if (ownedPrevious && previous != null && previous != texture) Destroy(previous);
    }

    void ClearSource()
    {
        ImageBytes = null;
        ImageHash = "";
        PreviewBytes = null;
        DropSource();
    }

    void DropSource()
    {
        if (source == null) return;
        Destroy(source);
        source = null;
    }

    public bool LoadFromFile(string path)
    {
        if (!File.Exists(path)) return false;
        return LoadFromBytes(File.ReadAllBytes(path), Path.GetFileNameWithoutExtension(path));
    }

    public bool LoadFromBytes(byte[] bytes, string fileName, bool alreadySaved = false)
    {
        Texture2D full = ImageLoader.LoadForTiles(bytes, MaxImageSize, out byte[] saveBytes, out Vector2Int originalSize, alreadySaved);
        if (full == null) return false;

        var size = new Vector2Int(full.width, full.height);
        int previewSize = Mathf.Clamp(Mathf.Max(size.x, size.y) / previewDivisor, minPreviewSize, maxPreviewSize);
        Texture2D preview = ImageLoader.Shrink(full, previewSize);

        DropSource();
        source = full;
        ImageBytes = saveBytes;
        ImageHash = ImageService.HashOf(saveBytes);
        PreviewBytes = ImageLoader.EncodeJpg(preview);
        SetImage(preview, fileName, true, originalSize, true, size);
        return true;
    }

    public void SetCalibration(float newPixelsPerCell, Vector2 newOffsetPixels)
    {
        pixelsPerCell = newPixelsPerCell;
        offsetPixels = newOffsetPixels;
        if (image != null) Apply();
        CalibrationChanged?.Invoke();
    }


    void Apply()
    {
        pixelsPerCell = Mathf.Max(1f, pixelsPerCell);
        float metersPerPixel = cellSize / pixelsPerCell;

        // Tamanho do mapa no mundo: cada pixel vale metersPerPixel metros.
        SizeInMeters = new Vector2(pixelSize.x, pixelSize.y) * metersPerPixel;

        // O Quad deitado no chão, centralizado na origem do mundo.
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        transform.localScale = new Vector3(SizeInMeters.x, SizeInMeters.y, 1f);
        transform.position = Vector3.zero;

        if (grid == null) return;

        Vector2 mapMin = -SizeInMeters / 2f;
        Vector2 mapMax = SizeInMeters / 2f;

        // Só importa o deslocamento dentro de um quadrado (de 0 a pixelsPerCell).
        Vector2 shift = new Vector2(
            Mathf.Repeat(offsetPixels.x, pixelsPerCell),
            Mathf.Repeat(offsetPixels.y, pixelsPerCell)) * metersPerPixel;

        // Com deslocamento, a grade começa um quadrado antes, para cobrir a faixa da borda.
        Vector2 gridOrigin = mapMin + shift;
        if (shift.x > 0.0001f) gridOrigin.x -= cellSize;
        if (shift.y > 0.0001f) gridOrigin.y -= cellSize;

        // Quantos quadrados cabem até a outra borda (arredondando para cima).
        int cellsX = Mathf.CeilToInt((mapMax.x - gridOrigin.x) / cellSize - 0.01f);
        int cellsY = Mathf.CeilToInt((mapMax.y - gridOrigin.y) / cellSize - 0.01f);

        grid.Configure(gridOrigin, cellsX, cellsY, cellSize);
    }

    // Chute inicial de pixels por quadrado. O mestre sempre pode corrigir depois.
    const int minGuessCells = 12;

    public static float GuessPixelsPerCell(int width, int height, string fileName)
    {
        // 1) Nome como "taverna_30x20": 30 quadrados de largura.
        if (!string.IsNullOrEmpty(fileName))
        {
            Match match = Regex.Match(fileName, @"(\d+)\s*[xX×]\s*(\d+)");
            // Ignora números grandes, que são resolução (ex.: 1920x1080), não quadrados.
            if (match.Success && int.TryParse(match.Groups[1].Value, out int cellsX) && cellsX >= 2 && cellsX <= 200)
                return (float)width / cellsX;
        }

        // 2) Tamanhos de quadrado comuns em mapas prontos.
        int[] common = { 70, 100, 140, 200, 50, 128, 256 };
        int longest = Mathf.Max(width, height);
        foreach (int size in common)
            if (width % size == 0 && height % size == 0 && longest / size >= minGuessCells)
                return size;

        // 3) Sem pista: assume cerca de 30 quadrados de largura.
        return width / 30f;
    }
}
