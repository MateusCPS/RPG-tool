using System;
using UnityEngine;
using UnityEngine.UI;

public class PanelWindow : MonoBehaviour
{
    [SerializeField] Canvas canvas;
    [SerializeField] string layoutKey;
    [SerializeField] Vector2 minSize = new Vector2(220f, 120f);
    [SerializeField] bool resizeHeight;

    RectTransform panel;
    RectTransform area;
    Vector2 defaultPosition;
    Vector2 defaultSize;
    bool initialized;
    public event Action<bool> VisibilityChanged;

    void Awake()
    {
        panel = (RectTransform)transform;
        area = (RectTransform)panel.parent;
        defaultPosition = panel.anchoredPosition;
        defaultSize = panel.sizeDelta;
        initialized = true;
    }

    void OnEnable() => VisibilityChanged?.Invoke(true);

    void OnDisable() => VisibilityChanged?.Invoke(false);

    void Start() => Load();

    public void Move(Vector2 screenDelta)
    {
        panel.anchoredPosition += screenDelta / canvas.scaleFactor;
        KeepInside();
    }

    public void Resize(Vector2 screenDelta)
    {
        Vector2 delta = screenDelta / canvas.scaleFactor;
        Vector2 pivot = panel.pivot;
        Rect bounds = area.rect;
        Vector2 size = panel.sizeDelta;
        Vector2 position = panel.anchoredPosition;

        float width = PanelLayoutRules.ClampSize(panel.rect.width + delta.x, MinWidth(), bounds.width);
        float addedWidth = width - panel.rect.width;
        size.x += addedWidth;
        position.x += addedWidth * pivot.x;

        if (resizeHeight)
        {
            float height = PanelLayoutRules.ClampSize(panel.rect.height - delta.y, minSize.y, bounds.height);
            float addedHeight = height - panel.rect.height;
            size.y += addedHeight;
            position.y -= addedHeight * (1f - pivot.y);
        }

        panel.sizeDelta = size;
        panel.anchoredPosition = position;
        KeepInside();
    }

    public void Save()
    {
        PlayerPrefs.SetFloat(Key("x"), panel.anchoredPosition.x);
        PlayerPrefs.SetFloat(Key("y"), panel.anchoredPosition.y);
        PlayerPrefs.SetFloat(Key("w"), panel.sizeDelta.x);
        PlayerPrefs.SetFloat(Key("h"), panel.sizeDelta.y);
        PlayerPrefs.Save();
    }

    public void ResetLayout()
    {
        PlayerPrefs.DeleteKey(Key("x"));
        PlayerPrefs.DeleteKey(Key("y"));
        PlayerPrefs.DeleteKey(Key("w"));
        PlayerPrefs.DeleteKey(Key("h"));
        PlayerPrefs.Save();

        if (!initialized) return;
        panel.anchoredPosition = defaultPosition;
        panel.sizeDelta = defaultSize;
    }

    void Load()
    {
        if (!PlayerPrefs.HasKey(Key("x"))) return;

        panel.anchoredPosition = new Vector2(PlayerPrefs.GetFloat(Key("x")), PlayerPrefs.GetFloat(Key("y")));
        Vector2 size = panel.sizeDelta;
        size.x = Mathf.Max(PlayerPrefs.GetFloat(Key("w"), size.x), MinWidth());
        if (resizeHeight) size.y = PlayerPrefs.GetFloat(Key("h"), size.y);
        panel.sizeDelta = size;
        KeepInside();
    }

    float MinWidth()
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        return Mathf.Max(minSize.x, LayoutUtility.GetMinWidth(panel));
    }

    void KeepInside()
    {
        Rect rect = panel.rect;
        Vector2 local = panel.localPosition;
        Rect bounds = area.rect;

        float shiftX = PanelLayoutRules.ShiftInside(local.x + rect.xMin, local.x + rect.xMax, bounds.xMin, bounds.xMax);
        float shiftY = PanelLayoutRules.ShiftInside(local.y + rect.yMin, local.y + rect.yMax, bounds.yMin, bounds.yMax);
        panel.anchoredPosition += new Vector2(shiftX, shiftY);
    }

    string Key(string part) => $"panel.{layoutKey}.{part}";
}
