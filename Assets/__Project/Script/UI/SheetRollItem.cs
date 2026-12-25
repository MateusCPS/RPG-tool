using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SheetRollItem : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text formulaText;
    [SerializeField] Color validColor = new Color32(170, 170, 180, 255);
    [SerializeField] Color invalidColor = new Color32(230, 120, 110, 255);

    Action<int> clicked;
    int index;

    void Awake() => button.onClick.AddListener(OnClick);
    void OnDestroy() => button.onClick.RemoveListener(OnClick);

    void OnClick() => clicked?.Invoke(index);

    public void Show(int itemIndex, SheetRoll roll, bool canRoll, Action<int> onClick)
    {
        index = itemIndex;
        clicked = onClick;

        bool valid = DiceFormula.TryParse(roll.Formula, out _);
        nameText.SetText(roll.Name.Length > 0 ? roll.Name : "Rolagem");
        formulaText.SetText(roll.Formula.Length > 0 ? roll.Formula : "sem fórmula");
        formulaText.color = valid ? validColor : invalidColor;
        button.interactable = canRoll && valid;
    }
}
