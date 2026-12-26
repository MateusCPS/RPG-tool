using System;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.PlayerLoop;
using UnityEngine.Rendering;


public class TokenView : MonoBehaviour
{
    [SerializeField] MeshRenderer image;                 
    [SerializeField] MeshRenderer selection;            
    [SerializeField] float restHeight = 0.05f;           
    [SerializeField] float dragHeight = 0.15f;           
    [SerializeField, Range(0.5f, 1f)] float fill = 0.95f;
    [SerializeField] float dragScale = 1.1f;        
    [SerializeField] TokenStatusDisplay status;
    [SerializeField] NetworkToken network;

    [SerializeField] TextMeshPro initialLabel;
    [SerializeField, Range(0f, 1f)] float placeholderSaturation = 0.45f;
    [SerializeField, Range(0f, 1f)] float placeholderBrightness = 0.7f;

    [SerializeField] float smoothing = 15f;
    [SerializeField] float remoteTimeout = 0.3f;

    [Header("Direção")]
    [SerializeField] Color facingColor = new Color(1f, 1f, 1f, 0.9f);
    [SerializeField] float facingLength = 0.2f;
    [SerializeField] float facingWidth = 0.24f;
    [SerializeField] float handleRadius = 0.25f;


    [Header("Marca de chegada")]
    [SerializeField, Range(0.1f, 1f)] float markAlpha = 0.5f;
    [SerializeField] float markLift = 0.005f;

    public TokenData Data { get; private set; }
    public NetworkToken Network => network;
    public Texture2D Image => texture;
    public bool IsMark { get; private set; }

    float cellSize = 1.5f;
    bool dragging;
    bool remoteDragging;
    float lastRemoteTime;
    Vector3 target;
    bool selected;
    Material imageMaterial; 
    Texture2D texture;
    bool ownsTexture;      
    Transform facingMarker;
    Mesh facingMesh;
    Material facingMaterial;
    bool previewingFacing;
    float previewFacing;

    public void Init(TokenData data, Texture2D texture, float newCellSize, bool ownsTexture = false)
    {
        Data = data;
        cellSize = newCellSize;
        this.texture = texture;
        this.ownsTexture = ownsTexture;

        CreateFacingMarker();
        imageMaterial = image.material; // cria a cópia do material só para este token
        bool hasImage = texture != null;
        if (hasImage) imageMaterial.mainTexture = texture;
        else imageMaterial.color = PlaceholderColor(data.displayName);

        initialLabel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        initialLabel.gameObject.SetActive(!hasImage);
        image.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // deita o Quad

        // A marcação de seleção fica deitada, um pouco abaixo da imagem, e começa escondida.
        if (selection != null)
        {
            selection.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            selection.transform.localPosition = new Vector3(0f, -0.01f, 0f);
            selection.enabled = false;
        }

        gameObject.name = $"Token - {data.displayName}";
        Refresh();
        transform.position = target;
    }

    public void InitAsMark(TokenData data, Texture2D sharedTexture, float newCellSize)
    {
        IsMark = true;
        if (status != null) status.ShowAsMark();
        Init(data, sharedTexture, newCellSize);

        imageMaterial.color = Faded(imageMaterial.color);
        facingMaterial.color = Faded(facingMaterial.color);
        initialLabel.color = Faded(initialLabel.color);
        gameObject.name = $"Marca - {data.displayName}";
    }

    Color Faded(Color color)
    {
        color.a *= markAlpha;
        return color;
    }

    public void SetImage(Texture2D newTexture)
    {
        if (ownsTexture && texture != null) Destroy(texture);

        texture = newTexture;
        ownsTexture = false;
        imageMaterial.mainTexture = newTexture;
        imageMaterial.color = Color.white;
        initialLabel.gameObject.SetActive(false);    
    }
    
    public void PreviewFacing(float degrees)
    {
        previewingFacing = true;
        previewFacing = degrees;
        PlaceFacing(degrees);
    }

    public void EndFacingPreview()
    {
        previewingFacing = false;
        PlaceFacing(Data.facing);
    }

    public bool IsOnFacingHandle(Vector3 worldPoint)
    {
        Vector3 handle = facingMarker.position;
        float radius = Data.size * cellSize * handleRadius;
        float dx = worldPoint.x - handle.x;
        float dz = worldPoint.z - handle.z;
        return dx * dx + dz * dz <= radius * radius;
    }

    // O ponto do chão está em cima deste token?
    public bool Contains(Vector3 worldPoint)
    {
        float half = Data.size * cellSize / 2f;
        Vector3 center = transform.position;
        return Mathf.Abs(worldPoint.x - center.x) <= half
            && Mathf.Abs(worldPoint.z - center.z) <= half;
    }

    public bool Touches(Vector3 a, Vector3 b)
    {
        float half = Data.size * cellSize / 2f;
        Vector3 center = transform.position;
        return Mathf.Min(a.x, b.x) <= center.x + half && Mathf.Max(a.x, b.x) >= center.x - half
            && Mathf.Min(a.z, b.z) <= center.z + half && Mathf.Max(a.z, b.z) >= center.z - half;
    }

    public void SetDragging(bool value)
    {
        dragging = value;
        Refresh();
    }

    public void SetShown(bool shown)
    {
        foreach (Renderer part in GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = !shown;
    }

    public void SetSelected(bool value)
    {
        selected = value;
        if (selection != null) selection.enabled = value;
    }

    // Durante o arraste: move só a aparência; os dados mudam ao soltar.
    public void MoveVisual(Vector3 worldPoint)
    {
        transform.position = new Vector3(worldPoint.x, dragHeight, worldPoint.z);
    }

    // Atualiza tamanho e, se não estiver sendo arrastado, a posição a partir dos dados.
    public void Refresh()
    {
        float cell = Data.size * cellSize;
        float scale = dragging || remoteDragging ? dragScale : 1f;

        float imageSize = cell * fill * scale;
        image.transform.localScale = new Vector3(imageSize, imageSize, 1f);

        // A seleção ocupa o quadrado inteiro; como a imagem é um pouco menor, sobra uma borda.
        if (selection != null)
        {
            float selectionSize = cell * scale;
            selection.transform.localScale = new Vector3(selectionSize, selectionSize, 1f);
        }

        if (!dragging && !remoteDragging)
            target = new Vector3(Data.x, IsMark ? restHeight + markLift : restHeight, Data.z);

        if(initialLabel.gameObject.activeSelf)
        {
            initialLabel.text = Initial(Data.displayName);
            if (!IsMark) imageMaterial.color = PlaceholderColor(Data.displayName);
            initialLabel.transform.localScale = Vector3.one * Data.size * scale;
        }
        if (status != null) status.Refresh(Data, cellSize);
        PlaceFacing(previewingFacing ? previewFacing : Data.facing);
    }

    void CreateFacingMarker()
    {
        var go = new GameObject("Direção");
        go.transform.SetParent(transform, false);
        facingMarker = go.transform;

        facingMesh = new Mesh();
        facingMesh.vertices = new[] { new Vector3(0f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, -0.5f) };
        facingMesh.triangles = new[] { 0, 1, 2 };
        facingMesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = facingMesh;

        var markerRenderer = go.AddComponent<MeshRenderer>();
        facingMaterial = new Material(image.sharedMaterial);
        facingMaterial.mainTexture = null;
        facingMaterial.color = facingColor;
        markerRenderer.sharedMaterial = facingMaterial;
        markerRenderer.shadowCastingMode = ShadowCastingMode.Off;
        markerRenderer.receiveShadows = false;
    }

    void PlaceFacing(float degrees)
    {
        float cell = Data.size * cellSize * (dragging || remoteDragging ? dragScale : 1f);
        float length = cell * facingLength;
        float width = cell * facingWidth;
        Quaternion turn = Quaternion.Euler(0f, degrees, 0f);
        facingMarker.localRotation = turn;
        facingMarker.localPosition = turn * new Vector3(0f, 0f, cell * 0.5f + length * 0.4f);
        facingMarker.localScale = new Vector3(width, 1f, length);
    }

    public static string Initial(string name)
    {
        string trimmed = name.Trim();
        return trimmed.Length > 0 ? char.ToUpperInvariant(trimmed[0]).ToString() : "?";
    }

    Color PlaceholderColor(string name) =>
        Color.HSVToRGB(PlaceholderHue(name), placeholderSaturation, placeholderBrightness);

    public static float PlaceholderHue(string name)
    {
        uint hash = 2166136261;
        foreach (char c in name) hash = (hash ^ c) * 16777619;
        return (hash % 360) / 360f;
    }

    public void ShowRemoteDrag(Vector3 point)
    {
        if(dragging) return;

        lastRemoteTime = Time.time;
        target = new Vector3(point.x, dragHeight, point.z);

        if (!remoteDragging)
        {
            remoteDragging = true;
            Refresh();
        } 
    }

    public void EndRemoteDrag()
    {
        remoteDragging = false;
        Refresh();
    }

    void Update()
    {
        if (remoteDragging && Time.time - lastRemoteTime > remoteTimeout)
        EndRemoteDrag();

        if (dragging) return;

        Vector3 position = transform.position;
        if((position - target).sqrMagnitude < 0.000001f) return;

        float t = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
        transform.position = Vector3.Lerp(position, target, t);
    }

    // Ao apagar o token, libera a memória do material e da imagem (se ela era só dele).
    void OnDestroy()
    {
        if (imageMaterial != null) Destroy(imageMaterial);
        if (facingMaterial != null) Destroy(facingMaterial);
        if (facingMesh != null) Destroy(facingMesh);
        if (ownsTexture && texture != null) Destroy(texture);
    }
}
