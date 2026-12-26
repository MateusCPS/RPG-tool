using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SheetEditor : MonoBehaviour
{
    [SerializeField] RectTransform content;

    [Header("Dados")]
    [SerializeField] TMP_InputField nameField;
    [SerializeField] TMP_InputField adventureField;
    [SerializeField] TMP_InputField speedField;
    [SerializeField] TMP_InputField hpField;
    [SerializeField] TMP_InputField maxHpField;
    [SerializeField] GameObject kindRow;
    [SerializeField] TMP_Text kindLabel;
    [SerializeField] GameObject sizeRow;
    [SerializeField] TMP_Text sizeLabel;
    [SerializeField] GameObject speedRow;
    [SerializeField] GameObject statusRow;
    [SerializeField] TMP_Text statusLabel;

    [Header("Listas")]
    [SerializeField] SheetFieldRow resourceTemplate;
    [SerializeField] SheetFieldRow attributeTemplate;
    [SerializeField] SheetFieldRow rollTemplate;
    [SerializeField] SheetFieldRow sectionTemplate;
    [SerializeField] Button addResourceButton;
    [SerializeField] Button addAttributeButton;
    [SerializeField] Button addRollButton;
    [SerializeField] Button addSectionButton;

    ItemPool<SheetFieldRow> resources;
    ItemPool<SheetFieldRow> attributes;
    ItemPool<SheetFieldRow> rolls;
    ItemPool<SheetFieldRow> sections;
    CharacterSheet draft;

    public void Show(CharacterSheet sheet, bool canChangeToken)
    {
        resources ??= new ItemPool<SheetFieldRow>(resourceTemplate);
        attributes ??= new ItemPool<SheetFieldRow>(attributeTemplate);
        rolls ??= new ItemPool<SheetFieldRow>(rollTemplate);
        sections ??= new ItemPool<SheetFieldRow>(sectionTemplate);

        draft = SheetSerializer.Copy(sheet);
        nameField.SetTextWithoutNotify(draft.Name);
        adventureField.SetTextWithoutNotify(draft.Adventure);
        speedField.SetTextWithoutNotify($"{draft.Speed:0.##}");
        hpField.SetTextWithoutNotify(draft.Hp.ToString());
        maxHpField.SetTextWithoutNotify(draft.MaxHp.ToString());
        kindRow.SetActive(canChangeToken);
        sizeRow.SetActive(canChangeToken);
        speedRow.SetActive(canChangeToken);
        ShowChoices();
        ShowResources();
        ShowAttributes();
        ShowRolls();
        ShowSections();
        content.anchoredPosition = Vector2.zero;
    }

    public CharacterSheet Read()
    {
        draft.Name = nameField.text;
        draft.Adventure = adventureField.text;
        draft.Speed = SheetRules.ReadDistance(speedField.text, draft.Speed);
        draft.MaxHp = SheetRules.ReadNumber(maxHpField.text, draft.MaxHp);
        draft.Hp = SheetRules.ReadNumber(hpField.text, draft.Hp);
        ReadLists();

        CharacterSheet sheet = SheetSerializer.Copy(draft);
        SheetRules.RemoveEmpty(sheet);
        return sheet;
    }

    public void NextKind()
    {
        draft.Kind = draft.Kind == SheetKind.Character ? SheetKind.Creature : SheetKind.Character;
        ShowChoices();
    }

    public void NextSize()
    {
        draft.Size = draft.Size % SheetRules.MaxSize + 1;
        ShowChoices();
    }

    public void NextStatus()
    {
        draft.Status = draft.Status == SheetStatus.Fallen ? SheetStatus.Active : draft.Status + 1;
        ShowChoices();
    }

    void ShowChoices()
    {
        kindLabel.SetText(SheetText.KindOf(draft.Kind));
        statusRow.SetActive(draft.Kind == SheetKind.Character);
        sizeLabel.SetText(SheetText.SizeOf(draft.Size));
        statusLabel.SetText(SheetText.StatusOf(draft.Status));
    }

    public void AddResource()
    {
        Add(draft.Resources, new SheetResource());
        ShowResources();
        resources[resources.Count - 1].Focus();
    }

    public void AddAttribute()
    {
        Add(draft.Attributes, new SheetAttribute());
        ShowAttributes();
        attributes[attributes.Count - 1].Focus();
    }

    public void AddRoll()
    {
        Add(draft.Rolls, new SheetRoll());
        ShowRolls();
        rolls[rolls.Count - 1].Focus();
    }

    public void AddSection()
    {
        Add(draft.Sections, new SheetSection());
        ShowSections();
        sections[sections.Count - 1].Focus();
    }

    void Add<T>(List<T> list, T item)
    {
        ReadLists();
        list.Add(item);
    }

    void RemoveResource(int index)
    {
        ReadLists();
        draft.Resources.RemoveAt(index);
        ShowResources();
    }

    void RemoveAttribute(int index)
    {
        ReadLists();
        draft.Attributes.RemoveAt(index);
        ShowAttributes();
    }

    void RemoveRoll(int index)
    {
        ReadLists();
        draft.Rolls.RemoveAt(index);
        ShowRolls();
    }

    void RemoveSection(int index)
    {
        ReadLists();
        draft.Sections.RemoveAt(index);
        ShowSections();
    }

    void ShowResources()
    {
        resources.SetCount(draft.Resources.Count);
        for (int i = 0; i < resources.Count; i++)
        {
            SheetResource item = draft.Resources[i];
            resources[i].Show(i, RemoveResource, item.Name, item.Current.ToString(), item.Max > 0 ? item.Max.ToString() : "");
        }
        addResourceButton.interactable = resources.Count < SheetRules.MaxItems;
    }

    void ShowAttributes()
    {
        attributes.SetCount(draft.Attributes.Count);
        for (int i = 0; i < attributes.Count; i++)
            attributes[i].Show(i, RemoveAttribute, draft.Attributes[i].Name, draft.Attributes[i].Value);
        addAttributeButton.interactable = attributes.Count < SheetRules.MaxItems;
    }

    void ShowRolls()
    {
        rolls.SetCount(draft.Rolls.Count);
        for (int i = 0; i < rolls.Count; i++)
            rolls[i].Show(i, RemoveRoll, draft.Rolls[i].Name, draft.Rolls[i].Formula);
        addRollButton.interactable = rolls.Count < SheetRules.MaxItems;
    }

    void ShowSections()
    {
        sections.SetCount(draft.Sections.Count);
        for (int i = 0; i < sections.Count; i++)
            sections[i].Show(i, RemoveSection, draft.Sections[i].Title, draft.Sections[i].Text);
        addSectionButton.interactable = sections.Count < SheetRules.MaxSections;
    }

    void ReadLists()
    {
        for (int i = 0; i < resources.Count; i++)
        {
            draft.Resources[i].Name = resources[i].TextOf(0);
            draft.Resources[i].Current = resources[i].NumberOf(1);
            draft.Resources[i].Max = resources[i].NumberOf(2);
        }
        for (int i = 0; i < attributes.Count; i++)
        {
            draft.Attributes[i].Name = attributes[i].TextOf(0);
            draft.Attributes[i].Value = attributes[i].TextOf(1);
        }
        for (int i = 0; i < rolls.Count; i++)
        {
            draft.Rolls[i].Name = rolls[i].TextOf(0);
            draft.Rolls[i].Formula = rolls[i].TextOf(1);
        }
        for (int i = 0; i < sections.Count; i++)
        {
            draft.Sections[i].Title = sections[i].TextOf(0);
            draft.Sections[i].Text = sections[i].TextOf(1);
        }
    }
}
