using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class VisionShade : MonoBehaviour
{
    [SerializeField] MapFog fog;
    [SerializeField] MapBoard map;
    [SerializeField] TokenManager tokens;
    [SerializeField] SessionService session;
    [SerializeField] TableAmbience ambience;
    [SerializeField] Shader shader;
    [SerializeField] float height = 0.017f;
    [SerializeField] float marginFactor = 2f;
    [SerializeField, Range(0f, 1f)] float playerNightDarkness = 0.35f;
    [SerializeField, Range(0f, 1f)] float masterShade = 0.15f;
    [SerializeField] float redrawInterval = 0.1f;

    static readonly int MaskId = Shader.PropertyToID("_Mask");
    static readonly int OutsideId = Shader.PropertyToID("_Outside");
    static readonly int ExpandId = Shader.PropertyToID("_Expand");
    static readonly int MaskScaleId = Shader.PropertyToID("_MaskScale");

    GameObject surface;
    Material material;
    Texture2D texture;
    byte[] mask;
    bool dirty = true;
    bool hasViewers;
    float nextRedraw;
    float shownOutside = -1f;

    void Awake()
    {
        surface = new GameObject("Sombra fora da visão");
        surface.transform.SetParent(transform, false);
        surface.AddComponent<MeshFilter>().sharedMesh = map.GetComponent<MeshFilter>().sharedMesh;

        var surfaceRenderer = surface.AddComponent<MeshRenderer>();
        material = new Material(shader);
        surfaceRenderer.sharedMaterial = material;
        surfaceRenderer.shadowCastingMode = ShadowCastingMode.Off;
        surfaceRenderer.receiveShadows = false;
        surface.SetActive(false);
    }

    void OnEnable()
    {
        fog.Changed += MarkDirty;
        map.MapChanged += MarkDirty;
        map.CalibrationChanged += MarkDirty;
        tokens.TokenChanged += OnTokenChanged;
        tokens.TokenListChanged += MarkDirty;
        tokens.PermissionsChanged += MarkDirty;
        dirty = true;
    }

    void OnDisable()
    {
        fog.Changed -= MarkDirty;
        map.MapChanged -= MarkDirty;
        map.CalibrationChanged -= MarkDirty;
        tokens.TokenChanged -= OnTokenChanged;
        tokens.TokenListChanged -= MarkDirty;
        tokens.PermissionsChanged -= MarkDirty;
    }

    void OnDestroy()
    {
        Destroy(material);
        if (texture != null) Destroy(texture);
    }

    void OnTokenChanged(TokenView token) => dirty = true;

    void MarkDirty() => dirty = true;

    void LateUpdate()
    {
        if (fog.Grid == null || map.SizeInMeters.x <= 0f || map.SizeInMeters.y <= 0f)
        {
            Show(false);
            return;
        }

        if (dirty && Time.unscaledTime >= nextRedraw)
        {
            nextRedraw = Time.unscaledTime + redrawInterval;
            Redraw();
        }

        float darkness = Darkness();
        bool show = darkness > 0.001f && texture != null;
        Show(show);
        if (!show) return;

        float outside = 1f - darkness;
        if (outside == shownOutside) return;
        shownOutside = outside;
        material.SetFloat(OutsideId, outside);
    }

    float Darkness()
    {
        if (tokens.CanManageTokens) return hasViewers ? masterShade : 0f;
        return ambience.Active ? playerNightDarkness * ambience.Blend : 0f;
    }

    void Show(bool show)
    {
        if (surface.activeSelf != show) surface.SetActive(show);
    }

    void Redraw()
    {
        dirty = false;
        FogGrid grid = fog.Grid;
        if (texture == null || texture.width != grid.Columns || texture.height != grid.Rows)
        {
            if (texture != null) Destroy(texture);
            texture = new Texture2D(grid.Columns, grid.Rows, TextureFormat.R8, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            mask = new byte[grid.Count];
            material.SetTexture(MaskId, texture);
        }

        Array.Clear(mask, 0, mask.Length);
        bool master = tokens.CanManageTokens;
        string me = master ? "" : session.PlayerId;
        hasViewers = false;

        IReadOnlyList<TokenView> list = tokens.Tokens;
        for (int i = 0; i < list.Count; i++)
        {
            TokenData data = list[i].Data;
            if (data == null || data.hidden || string.IsNullOrEmpty(data.ownerId)) continue;
            if (!master && data.ownerId != me) continue;

            hasViewers = true;
            fog.MarkSeen(data, mask);
        }

        texture.SetPixelData(mask, 0);
        texture.Apply(false);
        Fit(grid);
    }

    void Fit(FogGrid grid)
    {
        Vector2 mapSize = map.SizeInMeters;
        float margin = Mathf.Max(mapSize.x, mapSize.y) * marginFactor;
        var size = new Vector2(mapSize.x + margin * 2f, mapSize.y + margin * 2f);

        surface.transform.SetPositionAndRotation(new Vector3(0f, height, 0f), Quaternion.Euler(90f, 0f, 0f));
        surface.transform.localScale = new Vector3(size.x, size.y, 1f);
        material.SetVector(ExpandId, new Vector4(size.x / mapSize.x, size.y / mapSize.y, 0f, 0f));
        material.SetVector(MaskScaleId, new Vector4(
            (float)grid.ImageWidth / (grid.Columns * grid.CellSize),
            (float)grid.ImageHeight / (grid.Rows * grid.CellSize), 0f, 0f));
    }
}
