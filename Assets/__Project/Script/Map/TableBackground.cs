using UnityEngine;
using UnityEngine.Rendering;

public class TableBackground : MonoBehaviour
{
    [SerializeField] MapBoard map;
    [SerializeField] Texture2D texture;
    [SerializeField] Color tint = Color.white;
    [SerializeField] float repeatsAcrossMap = 4f;
    [SerializeField] float marginFactor = 2f;
    [SerializeField] float height = -0.01f;

    GameObject surface;
    Material material;

    void Awake()
    {
        surface = new GameObject("Fundo");
        surface.transform.SetParent(transform, false);
        surface.AddComponent<MeshFilter>().sharedMesh = map.GetComponent<MeshFilter>().sharedMesh;

        var surfaceRenderer = surface.AddComponent<MeshRenderer>();
        material = new Material(map.GetComponent<MeshRenderer>().sharedMaterial);
        material.mainTexture = texture;
        material.color = tint;
        surfaceRenderer.sharedMaterial = material;
        surfaceRenderer.shadowCastingMode = ShadowCastingMode.Off;
        surfaceRenderer.receiveShadows = false;

        surface.SetActive(false);
    }

    void OnEnable()
    {
        map.MapChanged += Fit;
        map.CalibrationChanged += Fit;
        Fit();
    }

    void OnDisable()
    {
        map.MapChanged -= Fit;
        map.CalibrationChanged -= Fit;
    }

    void OnDestroy() => Destroy(material);

    void Fit()
    {
        Vector2 mapSize = map.SizeInMeters;
        float longest = Mathf.Max(mapSize.x, mapSize.y);
        if (longest <= 0f)
        {
            surface.SetActive(false);
            return;
        }

        float margin = longest * marginFactor;
        var size = new Vector2(mapSize.x + margin * 2f, mapSize.y + margin * 2f);
        surface.transform.SetPositionAndRotation(new Vector3(0f, height, 0f), Quaternion.Euler(90f, 0f, 0f));
        surface.transform.localScale = new Vector3(size.x, size.y, 1f);

        float tileMeters = longest / Mathf.Max(0.01f, repeatsAcrossMap);
        Vector2 repeats = size / tileMeters;
        material.mainTextureScale = repeats;
        material.mainTextureOffset = -repeats / 2f;
        surface.SetActive(true);
    }
}
