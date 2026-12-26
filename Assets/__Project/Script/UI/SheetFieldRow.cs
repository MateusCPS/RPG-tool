using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SheetFieldRow : MonoBehaviour
{
    [SerializeField] TMP_InputField[] fields;
    [SerializeField] Button removeButton;

    Action<int> removed;
    int index;

    void Awake() => removeButton.onClick.AddListener(OnRemoveClicked);
    void OnDestroy() => removeButton.onClick.RemoveListener(OnRemoveClicked);

    void OnRemoveClicked() => removed?.Invoke(index);

    public string TextOf(int field) => fields[field].text;

    public int NumberOf(int field) => SheetRules.ReadNumber(fields[field].text, 0);

    public void Show(int rowIndex, Action<int> onRemove, params string[] values)
    {
        index = rowIndex;
        removed = onRemove;
        for (int i = 0; i < fields.Length; i++) fields[i].SetTextWithoutNotify(values[i]);
        LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
    }

    public void Focus() => fields[0].ActivateInputField();
}
