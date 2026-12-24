using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(100)]
public class TurnMarker : MonoBehaviour
{
    [SerializeField] InitiativeSync initiative;
    [SerializeField] TokenManager tokens;
    [SerializeField] TableGrid grid;
    [SerializeField] Material template;
    [SerializeField] Color color = new Color(1f, 0.78f, 0.24f, 1f);
    [SerializeField] float height = 0.045f;
    [SerializeField] float scale = 1.16f;
    [SerializeField] float pulse = 0.05f;
    [SerializeField] float pulsesPerSecond = 0.8f;
    [SerializeField, Range(0.2f, 1f)] float armLength = 0.5f;
    [SerializeField, Range(0.05f, 0.2f)] float thickness = 0.13f;

    Transform marker;
    Mesh mesh;
    Material material;
    TokenView target;
    bool dirty = true;

    void Awake()
    {
        mesh = CornersMesh(armLength, thickness);
        material = new Material(template);
        material.color = color;
        material.SetFloat("_Cull", (float)CullMode.Off);

        var go = new GameObject("Vez");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var markerRenderer = go.AddComponent<MeshRenderer>();
        markerRenderer.sharedMaterial = material;
        markerRenderer.shadowCastingMode = ShadowCastingMode.Off;
        markerRenderer.receiveShadows = false;
        marker = go.transform;
        go.SetActive(false);
    }

    void OnEnable()
    {
        initiative.Changed += MarkDirty;
        tokens.TokenListChanged += MarkDirty;
        dirty = true;
    }

    void OnDisable()
    {
        initiative.Changed -= MarkDirty;
        tokens.TokenListChanged -= MarkDirty;
    }

    void OnDestroy()
    {
        Destroy(mesh);
        Destroy(material);
    }

    void MarkDirty() => dirty = true;

    void LateUpdate()
    {
        if (dirty)
        {
            dirty = false;
            target = tokens.FindOnScreen(initiative.Shown.TurnId);
        }

        bool visible = target != null;
        if (marker.gameObject.activeSelf != visible) marker.gameObject.SetActive(visible);
        if (!visible) return;

        float wave = Mathf.Sin(Time.time * pulsesPerSecond * 2f * Mathf.PI);
        float half = target.Data.size * grid.CellSize * 0.5f * (scale + pulse * wave);
        Vector3 position = target.transform.position;
        marker.position = new Vector3(position.x, height, position.z);
        marker.localScale = new Vector3(half, 1f, half);
    }

    static Mesh CornersMesh(float arm, float thick)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                AddBar(vertices, triangles, x, z, x * (1f - arm), z * (1f - thick));
                AddBar(vertices, triangles, x, z * (1f - thick), x * (1f - thick), z * (1f - arm));
            }

        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddBar(List<Vector3> vertices, List<int> triangles, float x0, float z0, float x1, float z1)
    {
        int first = vertices.Count;
        vertices.Add(new Vector3(x0, 0f, z0));
        vertices.Add(new Vector3(x0, 0f, z1));
        vertices.Add(new Vector3(x1, 0f, z1));
        vertices.Add(new Vector3(x1, 0f, z0));
        triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
    }
}
