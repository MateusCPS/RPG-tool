using UnityEngine;
using UnityEngine.Rendering;

[DefaultExecutionOrder(100)]
public class SelectionBox : MonoBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] Camera cam;
    [SerializeField] Material template;
    [SerializeField] Color lineColor = new Color(0.35f, 0.65f, 1f, 0.95f);
    [SerializeField] Color fillColor = new Color(0.35f, 0.65f, 1f, 0.15f);
    [SerializeField] float height = 0.25f;
    [SerializeField] float widthPerZoom = 0.004f;

    LineRenderer line;
    Transform fill;
    Mesh fillMesh;
    Material lineMaterial;
    Material fillMaterial;

    void Awake()
    {
        lineMaterial = NewMaterial(lineColor);
        fillMaterial = NewMaterial(fillColor);
        CreateLine();
        CreateFill();
        Show(false);
    }

    void OnDestroy()
    {
        Destroy(lineMaterial);
        Destroy(fillMaterial);
        Destroy(fillMesh);
    }

    void LateUpdate()
    {
        bool visible = tokens.IsBoxing;
        if (line.gameObject.activeSelf != visible) Show(visible);
        if (!visible) return;

        Vector3 a = tokens.BoxStart;
        Vector3 b = tokens.BoxEnd;
        line.widthMultiplier = cam.orthographicSize * widthPerZoom;
        line.SetPosition(0, new Vector3(a.x, height, a.z));
        line.SetPosition(1, new Vector3(b.x, height, a.z));
        line.SetPosition(2, new Vector3(b.x, height, b.z));
        line.SetPosition(3, new Vector3(a.x, height, b.z));

        fill.position = new Vector3(Mathf.Min(a.x, b.x), height, Mathf.Min(a.z, b.z));
        fill.localScale = new Vector3(Mathf.Abs(b.x - a.x), 1f, Mathf.Abs(b.z - a.z));
    }

    void Show(bool visible)
    {
        line.gameObject.SetActive(visible);
        fill.gameObject.SetActive(visible);
    }

    void CreateLine()
    {
        var go = new GameObject("Contorno");
        go.transform.SetParent(transform, false);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = 4;
        line.alignment = LineAlignment.TransformZ;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sharedMaterial = lineMaterial;
    }

    void CreateFill()
    {
        fillMesh = new Mesh();
        fillMesh.vertices = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(1f, 0f, 0f) };
        fillMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        fillMesh.RecalculateBounds();

        var go = new GameObject("Fundo");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = fillMesh;
        var fillRenderer = go.AddComponent<MeshRenderer>();
        fillRenderer.sharedMaterial = fillMaterial;
        fillRenderer.shadowCastingMode = ShadowCastingMode.Off;
        fillRenderer.receiveShadows = false;
        fill = go.transform;
    }

    Material NewMaterial(Color color)
    {
        var material = new Material(template);
        material.color = color;
        material.SetFloat("_Cull", (float)CullMode.Off);
        return material;
    }
}
