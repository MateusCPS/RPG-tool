using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SheetListItem : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] Image background;
    [SerializeField] PortraitImage portrait;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text infoText;
    [SerializeField] Color normalColor = new Color32(46, 46, 54, 255);
    [SerializeField] Color selectedColor = new Color32(52, 104, 190, 255);

    Action<string> clicked;
    string entryId;

    void Awake() => button.onClick.AddListener(OnClick);
    void OnDestroy() => button.onClick.RemoveListener(OnClick);

    void OnClick() => clicked?.Invoke(entryId);

    public void Show(SheetEntry entry, CharacterSheet onTable, bool selected, Action<string> onClick)
    {
        entryId = entry.Id;
        clicked = onClick;

        string sheetName = onTable != null ? onTable.Name : entry.CanOpen ? entry.Sheet.Name : "Ficha danificada";
        nameText.SetText(sheetName);
        infoText.SetText(onTable != null ? $"Na mesa, vida {onTable.Hp}/{onTable.MaxHp}"
            : entry.CanOpen ? SheetText.ListInfo(entry.Sheet) : entry.Problem);
        portrait.Show(sheetName, entry.Portrait);
        background.color = selected ? selectedColor : normalColor;
    }
}
