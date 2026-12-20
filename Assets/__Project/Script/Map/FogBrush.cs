using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;

public class FogBrush : MonoBehaviour
{
    [SerializeField] MapFog fog;
    [SerializeField] TablePointer pointer;
    [SerializeField] TokenManager tokens;
    [SerializeField] TableCameraController cameraController;
    [SerializeField] Camera cam;
    [SerializeField] Material cursorTemplate;
    [SerializeField] float startSize = 6f;
    [SerializeField] float minSize = 1.5f;
    [SerializeField] float maxSize = 60f;
    [SerializeField] float cursorHeight = 0.04f;
    [SerializeField] float widthPerZoom = 0.004f;
    [SerializeField] int cursorSegments = 48;

    LineRenderer cursor;
    Material cursorMaterial;
    Vector3[] circle;
    bool painting;
    Vector3 last;

    public bool Active { get; private set; }
    public FogPaint Paint { get; set; } = FogPaint.Hidden;
    public float SizeMeters { get; private set; }

    void Awake()
    {
        SizeMeters = startSize;
        circle = new Vector3[cursorSegments];

        var go = new GameObject("Cursor do pincel");
        go.transform.SetParent(transform, false);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        cursor = go.AddComponent<LineRenderer>();
        cursor.useWorldSpace = true;
        cursor.loop = true;
        cursor.positionCount = cursorSegments;
        cursor.alignment = LineAlignment.TransformZ;
        cursor.shadowCastingMode = ShadowCastingMode.Off;
        cursor.receiveShadows = false;

        cursorMaterial = new Material(cursorTemplate);
        cursorMaterial.color = new Color(1f, 1f, 1f, 0.9f);
        cursorMaterial.SetFloat("_Cull", (float)CullMode.Off);
        cursor.sharedMaterial = cursorMaterial;
        go.SetActive(false);
    }

    void OnDestroy() => Destroy(cursorMaterial);

    public void SetActive(bool active)
    {
        if (Active == active) return;
        Active = active;
        tokens.TableInputEnabled = !active;
        cameraController.SingleTouchPan = !active;
        if (!active) EndStroke();
        cursor.gameObject.SetActive(false);
    }

    public void ChangeSize(float delta) => SizeMeters = Mathf.Clamp(SizeMeters + delta, minSize, maxSize);

    void Update()
    {
        if (!Active) return;
        UpdateCursor();

        Pointer device = Pointer.current;
        if (device == null || !device.press.isPressed || IsMultiTouch())
        {
            EndStroke();
            return;
        }
        if (!pointer.HasPoint) return;

        Vector3 point = pointer.WorldPoint;
        if (!painting)
        {
            if (!device.press.wasPressedThisFrame || IsPointerOverUI()) return;
            painting = true;
            last = point;
        }

        fog.PaintStroke(last, point, SizeMeters, Paint);
        last = point;
    }

    void EndStroke()
    {
        if (!painting) return;
        painting = false;
        fog.EndStroke();
    }

    void UpdateCursor()
    {
        bool show = pointer.HasPoint;
        if (cursor.gameObject.activeSelf != show) cursor.gameObject.SetActive(show);
        if (!show) return;

        Vector3 center = pointer.WorldPoint;
        for (int i = 0; i < circle.Length; i++)
        {
            float angle = i * Mathf.PI * 2f / circle.Length;
            circle[i] = new Vector3(center.x + Mathf.Cos(angle) * SizeMeters, cursorHeight, center.z + Mathf.Sin(angle) * SizeMeters);
        }
        cursor.SetPositions(circle);
        cursor.widthMultiplier = cam.orthographicSize * widthPerZoom;
    }

    static bool IsMultiTouch()
    {
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen == null) return false;

        int pressed = 0;
        foreach (TouchControl touch in touchscreen.touches)
            if (touch.press.isPressed && ++pressed > 1) return true;
        return false;
    }

    static bool IsPointerOverUI() =>
        EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
}
