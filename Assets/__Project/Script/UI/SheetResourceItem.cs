using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SheetResourceItem : MonoBehaviour
{
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_InputField valueField;
    [SerializeField] TMP_Text maxText;
    [SerializeField] Button minusButton;
    [SerializeField] Button plusButton;
    [SerializeField] GameObject bar;
    [SerializeField] Image fill;

    Action<int, int> changed;
    int index;
    int current;
    int max;

    void Awake()
    {
        minusButton.onClick.AddListener(Lower);
        plusButton.onClick.AddListener(Raise);
        valueField.onEndEdit.AddListener(OnValueTyped);
    }

    void OnDestroy()
    {
        minusButton.onClick.RemoveListener(Lower);
        plusButton.onClick.RemoveListener(Raise);
        valueField.onEndEdit.RemoveListener(OnValueTyped);
    }

    public void Show(int itemIndex, SheetResource resource, Color color, bool canChange, Action<int, int> onChange)
    {
        index = itemIndex;
        current = resource.Current;
        max = resource.Max;
        changed = onChange;

        nameText.SetText(resource.Name);
        maxText.SetText(max > 0 ? $"/ {max}" : "");
        if (!valueField.isFocused) valueField.SetTextWithoutNotify(current.ToString());
        valueField.interactable = canChange;
        minusButton.gameObject.SetActive(canChange);
        plusButton.gameObject.SetActive(canChange);

        bar.SetActive(max > 0);
        fill.color = color;
        fill.rectTransform.anchorMax = new Vector2(max > 0 ? (float)current / max : 0f, 1f);
    }

    void Lower() => Change(current - 1);
    void Raise() => Change(current + 1);

    void OnValueTyped(string text)
    {
        if (SheetRules.TryReadChange(text, current, out int value)) Change(value);
        valueField.SetTextWithoutNotify(current.ToString());
    }

    void Change(int value)
    {
        int limited = Mathf.Clamp(value, 0, max > 0 ? max : SheetRules.MaxNumber);
        if (limited != current) changed?.Invoke(index, limited);
    }
}
