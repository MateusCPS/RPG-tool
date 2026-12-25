using System;
using UnityEngine;

public class SheetView : MonoBehaviour
{
    public const int HpIndex = -1;

    [SerializeField] RectTransform content;
    [SerializeField] SheetResourceItem resourceTemplate;
    [SerializeField] SheetAttributeItem attributeTemplate;
    [SerializeField] SheetRollItem rollTemplate;
    [SerializeField] SheetSectionItem sectionTemplate;
    [SerializeField] GameObject attributesTitle;
    [SerializeField] GameObject attributesGrid;
    [SerializeField] GameObject rollsTitle;
    [SerializeField] GameObject rollsGrid;
    [SerializeField] Color hpColor = new Color32(76, 175, 109, 255);
    [SerializeField] Color resourceColor = new Color32(109, 143, 214, 255);

    ItemPool<SheetResourceItem> resources;
    ItemPool<SheetAttributeItem> attributes;
    ItemPool<SheetRollItem> rolls;
    ItemPool<SheetSectionItem> sections;

    public event Action<int, int> ResourceChanged;
    public event Action<int> RollClicked;

    public void Show(CharacterSheet sheet, bool canChange, bool canRoll)
    {
        resources ??= new ItemPool<SheetResourceItem>(resourceTemplate);
        attributes ??= new ItemPool<SheetAttributeItem>(attributeTemplate);
        rolls ??= new ItemPool<SheetRollItem>(rollTemplate);
        sections ??= new ItemPool<SheetSectionItem>(sectionTemplate);

        resources.SetCount(sheet.Resources.Count + 1);
        var hp = new SheetResource { Name = "Vida", Current = sheet.Hp, Max = sheet.MaxHp };
        resources[0].Show(HpIndex, hp, hpColor, canChange, OnResourceChanged);
        for (int i = 0; i < sheet.Resources.Count; i++)
            resources[i + 1].Show(i, sheet.Resources[i], resourceColor, canChange, OnResourceChanged);

        attributes.SetCount(sheet.Attributes.Count);
        for (int i = 0; i < sheet.Attributes.Count; i++) attributes[i].Show(sheet.Attributes[i]);

        rolls.SetCount(sheet.Rolls.Count);
        for (int i = 0; i < sheet.Rolls.Count; i++) rolls[i].Show(i, sheet.Rolls[i], canRoll, OnRollClicked);

        sections.SetCount(sheet.Sections.Count);
        for (int i = 0; i < sheet.Sections.Count; i++) sections[i].Show(sheet.Sections[i]);

        attributesTitle.SetActive(sheet.Attributes.Count > 0);
        attributesGrid.SetActive(sheet.Attributes.Count > 0);
        rollsTitle.SetActive(sheet.Rolls.Count > 0);
        rollsGrid.SetActive(sheet.Rolls.Count > 0);
    }

    public void ShowTop() => content.anchoredPosition = Vector2.zero;

    void OnResourceChanged(int index, int value) => ResourceChanged?.Invoke(index, value);

    void OnRollClicked(int index) => RollClicked?.Invoke(index);
}
