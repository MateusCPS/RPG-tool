using UnityEngine;
using TMPro;

public class ToolbarTooltip : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] float gap = 6f;

    RectTransform rect;

    void Awake()
    {
        rect = (RectTransform)transform;
        gameObject.SetActive(false);
    }

    public void Show(string text, RectTransform target)
    {
        label.SetText(text);
        Rect area = target.rect;
        rect.position = target.TransformPoint(new Vector3(area.center.x, area.yMin, 0f));
        rect.anchoredPosition += new Vector2(0f, -gap);
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);
}
