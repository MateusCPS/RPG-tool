using TMPro;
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
    [SerializeField] TableGrid grid;
    [SerializeField] TableCameraController cameraController;
    [SerializeField] Camera cam;
    [SerializeField] Material cursorTemplate;
    [SerializeField] float startSize = 6f;
    [SerializeField] float minSize = 1.5f;
    [SerializeField] float maxSize = 60f;
    [SerializeField] float sizeStep = 1.5f;
    [SerializeField] float widthStep = 0.5f;
    [SerializeField] float maxWidth = 6f;
    [SerializeField] float cursorHeight = 0.04f;
    [SerializeField] float widthPerZoom = 0.004f;
    [SerializeField] int cursorSegments = 48;
    [SerializeField] int maxPoints = 64;
    [SerializeField] float doubleTapSeconds = 0.35f;
    [Tooltip("Distância para fechar o polígono ou terminar a linha com toque duplo, em fração do zoom da câmera.")]
    [SerializeField] float closeDistancePerZoom = 0.05f;
    [SerializeField] float pointMarkerRadius = 0.3f;
    [SerializeField] Color wallColor = new Color(1f, 1f, 1f, 0.9f);
    [SerializeField] Color eraserColor = new Color(1f, 0.55f, 0.45f, 0.9f);

    LineRenderer cursor;
    LineRenderer outline;
    Material cursorMaterial;
    Material outlineMaterial;
    Vector3[] circle;
    Vector3[] points;
    int pointCount;
    bool painting;
    bool dragging;
    Vector3 last;
    Vector3 dragStart;
    Vector3 dragEnd;
    float lastTapTime = -10f;
    CellPaint shownPaint = (CellPaint)255;

    public bool Active { get; private set; }
    public CellPaint Paint { get; set; } = CellPaint.Wall;
    public WallTool Tool { get; private set; } = WallTool.Rectangle;
    public bool Filled { get; set; } = true;
    public bool SnapToGrid { get; set; } = true;
    public float SizeMeters { get; private set; }
    public float WidthMeters { get; private set; }

    public bool CanFill => Tool == WallTool.Rectangle || Tool == WallTool.Circle || Tool == WallTool.Polygon;
    public bool DrawsByPoints => Tool == WallTool.Polygon || Tool == WallTool.Line;
    public bool UsesSize => Tool == WallTool.Free || Tool == WallTool.Line || !Filled;
    public bool HasShapeInProgress => dragging || pointCount > 0;

    void Awake()
    {
        SizeMeters = startSize;
        circle = new Vector3[cursorSegments];
        points = new Vector3[Mathf.Max(3, maxPoints)];

        cursorMaterial = NewLineMaterial(wallColor);
        cursor = NewLine("Cursor do pincel", cursorMaterial, cursorSegments, true);

        outlineMaterial = NewLineMaterial(wallColor);
        outline = NewLine("Prévia da forma", outlineMaterial, 0, false);
    }

    void OnDestroy()
    {
        Destroy(cursorMaterial);
        Destroy(outlineMaterial);
    }

    public void SetActive(bool active)
    {
        if (Active == active) return;
        Active = active;
        tokens.TableInputEnabled = !active;
        cameraController.SingleTouchPan = !active;
        if (!active)
        {
            EndStroke();
            CancelShape();
        }
        cursor.gameObject.SetActive(false);
        outline.gameObject.SetActive(false);
    }

    public void SetTool(WallTool tool)
    {
        if (Tool == tool) return;
        EndStroke();
        CancelShape();
        Tool = tool;
    }

    public void StepSize(int direction)
    {
        if (Tool == WallTool.Free) SizeMeters = Mathf.Clamp(SizeMeters + direction * sizeStep, minSize, maxSize);
        else WidthMeters = Mathf.Clamp(WidthMeters + direction * widthStep, 0f, maxWidth);
    }

    public bool CancelShape()
    {
        bool had = HasShapeInProgress;
        dragging = false;
        pointCount = 0;
        return had;
    }

    public void FinishShape()
    {
        if (Tool == WallTool.Polygon && pointCount >= 3)
            fog.PaintPath(points, pointCount, true, Filled, WidthMeters, Paint);
        else if (Tool == WallTool.Line && pointCount >= 2)
            fog.PaintPath(points, pointCount, false, false, WidthMeters, Paint);
        pointCount = 0;
    }

    public void Undo()
    {
        if (dragging)
        {
            dragging = false;
            return;
        }
        if (pointCount > 0)
        {
            pointCount--;
            return;
        }
        fog.UndoEdit();
    }

    void Update()
    {
        if (!Active) return;

        HandleKeys();
        bool hasPoint = pointer.HasPoint;
        Vector3 raw = hasPoint ? pointer.WorldPoint : Vector3.zero;
        Vector3 point = Tool == WallTool.Free ? raw : Snapped(raw, Tool == WallTool.Circle && !dragging);
        UpdateCursor(hasPoint, Tool == WallTool.Free ? raw : point);

        Pointer device = Pointer.current;
        if (device != null)
        {
            if (Tool != WallTool.Free && RightPressed()) CancelShape();

            if (Tool == WallTool.Free) UpdateFree(device, hasPoint, raw);
            else if (DrawsByPoints) UpdatePoints(device, hasPoint, point);
            else UpdateDrag(device, hasPoint, point);
        }

        UpdateOutline(hasPoint, point);
    }

    void UpdateFree(Pointer device, bool hasPoint, Vector3 point)
    {
        if (!device.press.isPressed || IsMultiTouch())
        {
            EndStroke();
            return;
        }
        if (!hasPoint) return;

        if (!painting)
        {
            if (!device.press.wasPressedThisFrame || IsPointerOverUI()) return;
            painting = true;
            last = point;
            fog.BeginStroke();
        }

        fog.PaintStroke(last, point, SizeMeters, Paint);
        last = point;
    }

    void UpdateDrag(Pointer device, bool hasPoint, Vector3 point)
    {
        if (!dragging)
        {
            if (!hasPoint || !device.press.wasPressedThisFrame || IsPointerOverUI() || IsMultiTouch()) return;
            dragging = true;
            dragStart = point;
            dragEnd = point;
            return;
        }

        if (IsMultiTouch())
        {
            dragging = false;
            return;
        }
        if (hasPoint) dragEnd = point;
        if (device.press.isPressed) return;

        dragging = false;
        if (Tool == WallTool.Rectangle) fog.PaintRectangle(dragStart, dragEnd, Filled, WidthMeters, Paint);
        else fog.PaintCircle(dragStart, CircleRadius(), Filled, WidthMeters, Paint);
    }

    void UpdatePoints(Pointer device, bool hasPoint, Vector3 point)
    {
        if (!hasPoint || !device.press.wasPressedThisFrame || IsPointerOverUI() || IsMultiTouch()) return;

        float now = Time.unscaledTime;
        float close = cam.orthographicSize * closeDistancePerZoom;
        bool doubleTap = now - lastTapTime <= doubleTapSeconds;
        lastTapTime = now;

        if (Tool == WallTool.Polygon && pointCount >= 3 && Flat(point - points[0]) <= close)
        {
            FinishShape();
            return;
        }
        if (Tool == WallTool.Line && pointCount >= 2 && doubleTap && Flat(point - points[pointCount - 1]) <= close)
        {
            FinishShape();
            return;
        }
        if (pointCount > 0 && Flat(point - points[pointCount - 1]) < 0.001f) return;

        points[pointCount++] = point;
        if (pointCount >= points.Length) FinishShape();
    }

    void EndStroke()
    {
        if (!painting) return;
        painting = false;
        fog.EndStroke();
    }

    void HandleKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || IsTyping()) return;

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) FinishShape();
        if (keyboard.zKey.wasPressedThisFrame && keyboard.ctrlKey.isPressed) Undo();
    }

    Vector3 Snapped(Vector3 world, bool halfStep)
    {
        if (!SnapToGrid) return world;
        float step = halfStep ? grid.CellSize * 0.5f : grid.CellSize;
        Vector2 origin = grid.Min;
        return new Vector3(WallShapes.Snap(world.x, origin.x, step), 0f, WallShapes.Snap(world.z, origin.y, step));
    }

    float CircleRadius()
    {
        float radius = Flat(dragEnd - dragStart);
        if (!SnapToGrid) return radius;
        float step = grid.CellSize * 0.5f;
        return Mathf.Max(step, Mathf.Round(radius / step) * step);
    }

    void UpdateCursor(bool hasPoint, Vector3 center)
    {
        if (cursor.gameObject.activeSelf != hasPoint) cursor.gameObject.SetActive(hasPoint);
        if (!hasPoint) return;

        float radius = Tool == WallTool.Free ? SizeMeters : pointMarkerRadius;
        for (int i = 0; i < circle.Length; i++)
        {
            float angle = i * Mathf.PI * 2f / circle.Length;
            circle[i] = new Vector3(center.x + Mathf.Cos(angle) * radius, cursorHeight, center.z + Mathf.Sin(angle) * radius);
        }
        cursor.SetPositions(circle);
        cursor.widthMultiplier = cam.orthographicSize * widthPerZoom;
    }

    void UpdateOutline(bool hasPoint, Vector3 point)
    {
        if (shownPaint != Paint)
        {
            shownPaint = Paint;
            Color color = Paint == CellPaint.Wall ? wallColor : eraserColor;
            cursorMaterial.color = color;
            outlineMaterial.color = color;
        }

        int count = 0;
        bool loop = false;
        if (dragging && Tool == WallTool.Rectangle)
        {
            count = 4;
            loop = true;
            outline.positionCount = count;
            outline.SetPosition(0, Lifted(dragStart.x, dragStart.z));
            outline.SetPosition(1, Lifted(dragEnd.x, dragStart.z));
            outline.SetPosition(2, Lifted(dragEnd.x, dragEnd.z));
            outline.SetPosition(3, Lifted(dragStart.x, dragEnd.z));
        }
        else if (dragging && Tool == WallTool.Circle)
        {
            count = circle.Length;
            loop = true;
            float radius = CircleRadius();
            outline.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                float angle = i * Mathf.PI * 2f / count;
                outline.SetPosition(i, Lifted(dragStart.x + Mathf.Cos(angle) * radius, dragStart.z + Mathf.Sin(angle) * radius));
            }
        }
        else if (pointCount > 0)
        {
            count = pointCount + (hasPoint ? 1 : 0);
            loop = Tool == WallTool.Polygon && count >= 3;
            outline.positionCount = count;
            for (int i = 0; i < pointCount; i++) outline.SetPosition(i, Lifted(points[i].x, points[i].z));
            if (hasPoint) outline.SetPosition(pointCount, Lifted(point.x, point.z));
        }

        bool show = count >= 2;
        if (outline.gameObject.activeSelf != show) outline.gameObject.SetActive(show);
        if (!show) return;
        outline.loop = loop;
        outline.widthMultiplier = cam.orthographicSize * widthPerZoom;
    }

    Vector3 Lifted(float x, float z) => new Vector3(x, cursorHeight, z);

    static float Flat(Vector3 delta) => Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);

    Material NewLineMaterial(Color color)
    {
        var material = new Material(cursorTemplate);
        material.color = color;
        material.SetFloat("_Cull", (float)CullMode.Off);
        return material;
    }

    LineRenderer NewLine(string name, Material material, int positions, bool loop)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = loop;
        line.positionCount = positions;
        line.alignment = LineAlignment.TransformZ;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sharedMaterial = material;
        go.SetActive(false);
        return line;
    }

    static bool RightPressed() => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;

    static bool IsTyping()
    {
        GameObject focused = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return focused != null && focused.GetComponent<TMP_InputField>() != null;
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
