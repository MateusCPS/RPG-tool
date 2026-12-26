using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GrowingTextField : MonoBehaviour, IScrollHandler
{
    [SerializeField] TMP_InputField field;

    ScrollRect list;
    bool followCaret;

    void Awake()
    {
        list = GetComponentInParent<ScrollRect>();
        field.onValueChanged.AddListener(OnTextChanged);
    }

    void OnDestroy() => field.onValueChanged.RemoveListener(OnTextChanged);

    void OnTextChanged(string _)
    {
        LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
        followCaret = true;
    }

    public void OnScroll(PointerEventData eventData) => list.OnScroll(eventData);

    void LateUpdate()
    {
        if (!followCaret) return;
        followCaret = false;
        Canvas.ForceUpdateCanvases();
        KeepCaretInView();
    }

    void KeepCaretInView()
    {
        TMP_TextInfo info = field.textComponent.textInfo;
        if (info.characterCount == 0) return;

        int character = Mathf.Clamp(field.caretPosition, 0, info.characterCount - 1);
        TMP_LineInfo line = info.lineInfo[info.characterInfo[character].lineNumber];
        Rect view = list.viewport.rect;
        float bottom = HeightInView(line.descender);
        float top = HeightInView(line.ascender);

        float shift = bottom < view.yMin ? view.yMin - bottom : top > view.yMax ? view.yMax - top : 0f;
        list.content.anchoredPosition += new Vector2(0f, shift);
    }

    float HeightInView(float textHeight)
    {
        Vector3 world = field.textComponent.transform.TransformPoint(new Vector3(0f, textHeight, 0f));
        return list.viewport.InverseTransformPoint(world).y;
    }
}
