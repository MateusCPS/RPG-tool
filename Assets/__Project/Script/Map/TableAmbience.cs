using UnityEngine;
using UnityEngine.Rendering;

public class TableAmbience : MonoBehaviour
{
    [SerializeField] MapFog fog;
    [SerializeField] MapBoard map;
    [SerializeField] Shader shader;
    [SerializeField] float height = 0.015f;
    [SerializeField] float marginFactor = 2f;
    [SerializeField] float transitionSeconds = 2f;
    [SerializeField] Color dayTint = new Color(1f, 0.97f, 0.92f, 1f);
    [SerializeField] Color nightTint = new Color(0.40f, 0.56f, 0.60f, 1f);

    static readonly int TintId = Shader.PropertyToID("_Tint");

    GameObject surface;
    Material material;
    float night;
    float shownNight = -1f;

    public float Blend => night * night * (3f - 2f * night);
    public bool Active => surface.activeSelf;

    void Awake()
    {
        surface = new GameObject("Tom da mesa");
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

    void Update()
    {
        float target = fog.TimeOfDay == TimeOfDay.Night ? 1f : 0f;

        if (!surface.activeSelf || transitionSeconds <= 0f) night = target;
        else night = Mathf.MoveTowards(night, target, Time.deltaTime / transitionSeconds);

        if (night == shownNight) return;
        shownNight = night;
        material.SetColor(TintId, Color.Lerp(dayTint, nightTint, Blend));
    }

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
        surface.transform.SetPositionAndRotation(new Vector3(0f, height, 0f), Quaternion.Euler(90f, 0f, 0f));
        surface.transform.localScale = new Vector3(mapSize.x + margin * 2f, mapSize.y + margin * 2f, 1f);
        surface.SetActive(true);
    }
}
