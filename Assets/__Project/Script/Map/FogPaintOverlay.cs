using UnityEngine;
using UnityEngine.Rendering;

public class FogPaintOverlay : MonoBehaviour
{
    [SerializeField] MapFog fog;
    [SerializeField] MapBoard map;
    [SerializeField] FogBrush brush;
    [SerializeField] Material template;
    [SerializeField] float height = 0.025f;
    [SerializeField] Color32 openColor = new Color32(90, 220, 110, 80);
    [SerializeField] Color32 outlineColor = new Color32(235, 200, 60, 80);
    [SerializeField] Color32 hiddenColor = new Color32(170, 120, 235, 110);

    GameObject surface;
    Material material;
    Texture2D texture;
    Color32[] pixels;
    bool dirty = true;

    void Awake()
    {
        surface = new GameObject("Pintura da névoa");
        surface.transform.SetParent(transform, false);
        surface.AddComponent<MeshFilter>().sharedMesh = map.GetComponent<MeshFilter>().sharedMesh;

        var surfaceRenderer = surface.AddComponent<MeshRenderer>();
        material = new Material(template);
        material.color = Color.white;
        surfaceRenderer.sharedMaterial = material;
        surfaceRenderer.shadowCastingMode = ShadowCastingMode.Off;
        surfaceRenderer.receiveShadows = false;
        surface.SetActive(false);
    }

    void OnEnable() => fog.Changed += MarkDirty;

    void OnDisable() => fog.Changed -= MarkDirty;

    void OnDestroy()
    {
        Destroy(material);
        if (texture != null) Destroy(texture);
    }

    void MarkDirty() => dirty = true;

    void LateUpdate()
    {
        bool show = brush.Active && fog.Grid != null;
        if (surface.activeSelf != show)
        {
            surface.SetActive(show);
            dirty = true;
        }
        if (!show) return;

        Place();
        if (dirty) Redraw();
    }

    void Place()
    {
        Vector2 size = map.SizeInMeters;
        surface.transform.SetPositionAndRotation(new Vector3(0f, height, 0f), Quaternion.Euler(90f, 0f, 0f));
        surface.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    void Redraw()
    {
        dirty = false;
        FogGrid grid = fog.Grid;
        if (texture == null || texture.width != grid.Columns || texture.height != grid.Rows)
        {
            if (texture != null) Destroy(texture);
            texture = new Texture2D(grid.Columns, grid.Rows, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            pixels = new Color32[grid.Count];
            material.mainTexture = texture;
            material.mainTextureScale = new Vector2(
                (float)grid.ImageWidth / (grid.Columns * grid.CellSize),
                (float)grid.ImageHeight / (grid.Rows * grid.CellSize));
        }

        FogPaint[] painted = fog.Painted;
        var clear = new Color32(0, 0, 0, 0);
        for (int i = 0; i < pixels.Length; i++)
        {
            FogPaint paint = painted[i];
            pixels[i] = paint == FogPaint.Open ? openColor
                : paint == FogPaint.Outline ? outlineColor
                : paint == FogPaint.Hidden ? hiddenColor
                : clear;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false);
    }
}
