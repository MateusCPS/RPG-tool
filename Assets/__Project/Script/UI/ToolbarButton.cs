using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Button))]
public class ToolbarButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] string label;
    [SerializeField] PanelWindow panel;
    [SerializeField] ToolbarTooltip tooltip;
    [SerializeField] Color openColor = new Color32(52, 105, 190, 255);

    Button button;
    Color closedColor;

    void Awake()
    {
        button = GetComponent<Button>();
        closedColor = button.colors.normalColor;
    }

    void OnEnable()
    {
        if (panel == null) return;
        panel.VisibilityChanged += SetOpen;
        SetOpen(panel.isActiveAndEnabled);
    }

    void OnDisable()
    {
        if (panel == null) return;
        panel.VisibilityChanged -= SetOpen;
    }

    public void TogglePanel() => panel.gameObject.SetActive(!panel.gameObject.activeSelf);

    void SetOpen(bool open)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = open ? openColor : closedColor;
        colors.selectedColor = colors.normalColor;
        button.colors = colors;
    }

    public void OnPointerEnter(PointerEventData eventData) => tooltip.Show(label, (RectTransform)transform);

    public void OnPointerExit(PointerEventData eventData) => tooltip.Hide();
}
