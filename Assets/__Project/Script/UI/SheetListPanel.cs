using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SheetListPanel : MonoBehaviour
{
    [SerializeField] SheetService sheets;
    [SerializeField] SheetPanel sheetPanel;
    [SerializeField] TokenManager tokens;
    [SerializeField] GameObject panel;

    [Header("Lista")]
    [SerializeField] Image charactersTab;
    [SerializeField] Image creaturesTab;
    [SerializeField] SheetListItem itemTemplate;
    [SerializeField] TMP_Text emptyHint;
    [SerializeField] Color tabColor = new Color32(46, 46, 54, 255);
    [SerializeField] Color openTabColor = new Color32(52, 104, 190, 255);

    [Header("Ficha escolhida")]
    [SerializeField] GameObject buttons;
    [SerializeField] Button duplicateButton;
    [SerializeField] Button exportButton;
    [SerializeField] Button deleteButton;
    [SerializeField] ConfirmButton deleteConfirm;

    [Header("Colocar na mesa")]
    [SerializeField] GameObject placeGroup;
    [SerializeField] Button placeButton;
    [SerializeField] GameObject countGroup;
    [SerializeField] TMP_Text countText;
    [SerializeField] GameObject hiddenButton;
    [SerializeField] Image hiddenImage;
    [SerializeField] TMP_Text hiddenLabel;
    [SerializeField] int maxCopies = 20;

    [Header("Perguntas")]
    [SerializeField] GameObject templateQuestion;
    [SerializeField] GameObject importQuestion;
    [SerializeField] TMP_Text importText;

    readonly List<SheetEntry> shown = new List<SheetEntry>();
    ItemPool<SheetListItem> items;
    InputAction closeAction;
    SheetKind kind;
    string selectedId = "";
    SheetContents pendingImport;
    int copies = 1;
    bool placeHidden;

    SheetEntry Selected => sheets.Find(selectedId);

    void Awake()
    {
        items = new ItemPool<SheetListItem>(itemTemplate);
        closeAction = new InputAction("Fechar", binding: "<Keyboard>/escape");
    }

    void OnEnable()
    {
        sheets.Changed += OnSheetsChanged;
        tokens.PermissionsChanged += OnSheetsChanged;
        closeAction.performed += OnClosePressed;
        closeAction.Enable();
    }

    void OnDisable()
    {
        sheets.Changed -= OnSheetsChanged;
        tokens.PermissionsChanged -= OnSheetsChanged;
        closeAction.performed -= OnClosePressed;
        closeAction.Disable();
    }

    void OnDestroy() => closeAction.Dispose();

    void Start() => panel.SetActive(false);

    void OnClosePressed(InputAction.CallbackContext _) => panel.SetActive(false);

    void OnSheetsChanged()
    {
        if (panel.activeSelf) Refresh();
    }

    public void TogglePanel()
    {
        panel.SetActive(!panel.activeSelf);
        if (!panel.activeSelf) return;

        ShowQuestion(null);
        Refresh();
    }

    public void ShowKind(int newKind)
    {
        kind = (SheetKind)newKind;
        ShowQuestion(null);
        Refresh();
    }

    public void AskTemplate()
    {
        if (sheetPanel.CanLeave()) ShowQuestion(templateQuestion);
    }

    public void CreateFrom(int template)
    {
        ShowQuestion(null);
        SheetEntry entry = sheets.Create(kind, (SheetTemplate)template);
        if (entry == null) return;

        Select(entry.Id);
        sheetPanel.Edit();
    }

    public void Import()
    {
        if (!sheetPanel.CanLeave()) return;
        sheets.PickFile(contents =>
        {
            pendingImport = contents;
            SheetEntry existing = sheets.Find(contents.Sheet.Id);
            if (existing == null)
            {
                FinishImport(false);
                return;
            }

            importText.SetText($"\"{contents.Sheet.Name}\" já está na sua lista. {AgeOf(contents.Sheet, existing)}");
            ShowQuestion(importQuestion);
        });
    }

    public void ReplaceWithImported() => FinishImport(false);
    public void KeepBoth() => FinishImport(true);
    public void CancelQuestion() => ShowQuestion(null);

    public void DuplicateSelected()
    {
        if (!sheetPanel.CanLeave()) return;
        SheetEntry copy = sheets.Duplicate(Selected);
        if (copy != null) Select(copy.Id);
    }

    public void ExportSelected() => sheets.Export(Selected);

    public void DeleteSelected()
    {
        if (deleteConfirm.Click()) sheets.Delete(Selected);
    }

    public void FewerCopies() => SetCopies(copies - 1);
    public void MoreCopies() => SetCopies(copies + 1);

    void SetCopies(int count)
    {
        copies = Mathf.Clamp(count, 1, maxCopies);
        countText.SetText(copies.ToString());
    }

    public void ToggleHidden()
    {
        placeHidden = !placeHidden;
        ShowHidden();
    }

    void ShowHidden()
    {
        hiddenLabel.SetText(placeHidden ? "Chegar escondido: Sim" : "Chegar escondido: Não");
        hiddenImage.color = placeHidden ? openTabColor : tabColor;
    }

    public void PlaceSelected()
    {
        SheetEntry entry = Selected;
        if (entry.Sheet.Kind == SheetKind.Creature)
        {
            tokens.PlaceSheet(entry.Sheet, entry.Portrait, copies, placeHidden);
            return;
        }

        if (tokens.FindBySheet(entry.Id) != null) sheets.Announce($"\"{entry.Sheet.Name}\" já está na mesa.");
        else tokens.PlaceSheet(entry.Sheet, entry.Portrait, 1, false);
    }

    void FinishImport(bool asCopy)
    {
        ShowQuestion(null);
        SheetEntry entry = sheets.Import(pendingImport, asCopy);
        pendingImport = null;
        if (entry == null) return;

        kind = entry.Sheet.Kind;
        Select(entry.Id);
    }

    static string AgeOf(CharacterSheet imported, SheetEntry existing)
    {
        if (!existing.CanOpen) return "A que está na lista está danificada.";
        int order = imported.UpdatedAtUtc.CompareTo(existing.Sheet.UpdatedAtUtc);
        return order > 0 ? "A do arquivo é mais nova." : order < 0 ? "A do arquivo é mais antiga." : "As duas têm a mesma data.";
    }

    void ShowQuestion(GameObject question)
    {
        templateQuestion.SetActive(question == templateQuestion);
        importQuestion.SetActive(question == importQuestion);
        buttons.SetActive(question == null);
    }

    void Select(string id)
    {
        if (!sheetPanel.CanLeave()) return;

        selectedId = id;
        SheetEntry entry = Selected;
        if (entry.CanOpen) sheetPanel.Open(new LibrarySheet(sheets, id));
        if (entry.FromBackup) sheets.Announce("A ficha estava danificada; abrimos a cópia anterior.");
        deleteConfirm.Cancel();
        SetCopies(1);
        Refresh();
    }

    void Refresh()
    {
        shown.Clear();
        foreach (SheetEntry entry in sheets.Entries)
            if (KindOf(entry) == kind) shown.Add(entry);

        items.SetCount(shown.Count);
        for (int i = 0; i < shown.Count; i++) items[i].Show(shown[i], shown[i].Id == selectedId, Select);

        emptyHint.gameObject.SetActive(shown.Count == 0);
        emptyHint.SetText(kind == SheetKind.Character
            ? "Nenhum personagem ainda.\n\nNovo cria uma ficha. Importar traz um arquivo .ficha."
            : "Nenhum NPC ou monstro ainda.\n\nNovo cria um modelo, que serve para quantas cópias você quiser.");
        charactersTab.color = kind == SheetKind.Character ? openTabColor : tabColor;
        creaturesTab.color = kind == SheetKind.Creature ? openTabColor : tabColor;

        SheetEntry selected = Selected;
        bool inTab = selected != null && KindOf(selected) == kind;
        bool canUse = inTab && selected.CanOpen;
        duplicateButton.interactable = canUse;
        exportButton.interactable = canUse;
        deleteButton.interactable = inTab;
        RefreshPlacing(canUse);
    }

    void RefreshPlacing(bool canUse)
    {
        placeGroup.SetActive(tokens.CanManageTokens);
        placeButton.interactable = canUse;
        countGroup.SetActive(kind == SheetKind.Creature);
        hiddenButton.SetActive(kind == SheetKind.Creature);
        ShowHidden();
    }

    static SheetKind KindOf(SheetEntry entry) => entry.CanOpen ? entry.Sheet.Kind : SheetKind.Character;
}
