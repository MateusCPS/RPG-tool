using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SheetPanel : MonoBehaviour
{
    [SerializeField] SheetService sheets;
    [SerializeField] SheetSync sync;
    [SerializeField] TokenManager tokens;
    [SerializeField] ChatPanel chat;
    [SerializeField] GameObject panel;

    [Header("Cabeçalho")]
    [SerializeField] PortraitImage portrait;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text infoText;
    [SerializeField] GameObject portraitButton;
    [SerializeField] GameObject closeButton;

    [Header("Ver")]
    [SerializeField] SheetView view;
    [SerializeField] GameObject viewRow;
    [SerializeField] GameObject modelButton;
    [SerializeField] GameObject keepButton;

    [Header("Cópia diferente")]
    [SerializeField] GameObject differentGroup;
    [SerializeField] Button sendMineButton;
    [SerializeField] ConfirmButton useTableConfirm;

    [Header("Editar")]
    [SerializeField] SheetEditor editor;
    [SerializeField] GameObject editRow;
    [SerializeField] ConfirmButton cancelConfirm;

    InputAction closeAction;
    ISheetSource source;
    CharacterSheet original;
    byte[] newPortrait;
    bool changed;

    bool IsEditing => original != null;

    void Awake()
    {
        closeAction = new InputAction("Fechar", binding: "<Keyboard>/escape");
    }

    void OnEnable()
    {
        sheets.Changed += OnChanged;
        sync.Changed += OnChanged;
        tokens.TokenChanged += OnTokenChanged;
        tokens.TokenListChanged += OnChanged;
        tokens.PermissionsChanged += OnChanged;
        view.ResourceChanged += OnResourceChanged;
        view.RollClicked += OnRollClicked;
        closeAction.performed += OnClosePressed;
        closeAction.Enable();
    }

    void OnDisable()
    {
        sheets.Changed -= OnChanged;
        sync.Changed -= OnChanged;
        tokens.TokenChanged -= OnTokenChanged;
        tokens.TokenListChanged -= OnChanged;
        tokens.PermissionsChanged -= OnChanged;
        view.ResourceChanged -= OnResourceChanged;
        view.RollClicked -= OnRollClicked;
        closeAction.performed -= OnClosePressed;
        closeAction.Disable();
    }

    void OnDestroy() => closeAction.Dispose();

    void Start() => panel.SetActive(source != null);

    void OnChanged() => changed = true;

    void OnTokenChanged(TokenView token)
    {
        if (source is TableSheet sheet && sheet.IsFrom(token)) changed = true;
    }

    void LateUpdate()
    {
        if (!changed) return;
        changed = false;
        Refresh();
    }

    void OnClosePressed(InputAction.CallbackContext _)
    {
        if (!IsEditing) Close();
    }

    public bool CanLeave()
    {
        if (IsEditing) sheets.Announce("Salve ou cancele a ficha que está aberta antes de abrir outra.");
        return !IsEditing;
    }

    public void Open(ISheetSource newSource)
    {
        if (!CanLeave()) return;
        source = newSource;
        panel.SetActive(true);
        view.ShowTop();
        ShowMode();
        Refresh();
    }

    public void OpenToken(string tokenId) => Open(new TableSheet(sync, sheets, tokens, tokenId));

    public void Close()
    {
        source = null;
        original = null;
        panel.SetActive(false);
    }

    public void Edit()
    {
        original = SheetSerializer.Copy(source.Sheet);
        newPortrait = null;
        editor.Show(original, source.CanChangeToken);
        ShowMode();
    }

    public void SaveEdit()
    {
        if (source.Save(original, editor.Read(), newPortrait)) StopEditing();
    }

    public void CancelEdit()
    {
        bool unchanged = newPortrait == null && SheetSerializer.ToJson(editor.Read()) == SheetSerializer.ToJson(original);
        if (unchanged || cancelConfirm.Click()) StopEditing();
    }

    public void SaveAsModel()
    {
        if (source is TableSheet table) sheets.SaveAsModel(table.Sheet, table.CopyPortrait());
    }

    public void KeepTableCopy()
    {
        if (!(source is TableSheet table)) return;
        SheetEntry entry = sheets.Find(table.Sheet.Id);
        if (entry != null && !useTableConfirm.Click()) return;

        sheets.KeepTableCopy(table.Sheet, table.TokenId, entry?.Portrait ?? table.CopyPortrait());
        sheets.Announce($"\"{table.Sheet.Name}\" guardado em Meus.");
    }

    public void SendMyCopy() => sync.Offer(sheets.Find(source.Sheet.Id));

    public void PickPortrait()
    {
        sheets.PickPortrait(bytes =>
        {
            if (!IsEditing) return;
            newPortrait = bytes;
            portrait.Show(original.Name, bytes);
        });
    }

    void StopEditing()
    {
        original = null;
        newPortrait = null;
        ShowMode();
        Refresh();
    }

    void ShowMode()
    {
        view.gameObject.SetActive(!IsEditing);
        infoText.gameObject.SetActive(!IsEditing);
        closeButton.SetActive(!IsEditing);
        editor.gameObject.SetActive(IsEditing);
        editRow.SetActive(IsEditing);
        portraitButton.SetActive(IsEditing && source.CanChangeToken);
        if (!IsEditing) return;
        viewRow.SetActive(false);
        differentGroup.SetActive(false);
    }

    void ShowActions(CharacterSheet sheet)
    {
        var table = source as TableSheet;
        bool isMine = table != null && !tokens.CanManageTokens;
        SheetEntry entry = sheets.Find(sheet.Id);
        viewRow.SetActive(source.CanUse);
        modelButton.SetActive(table != null && !isMine);
        keepButton.SetActive(isMine && entry == null);
        differentGroup.SetActive(isMine && sheets.DiffersFromTable(sheet, table.TokenId));
        sendMineButton.interactable = entry != null && entry.CanOpen;
    }

    void Refresh()
    {
        if (source == null) return;
        if (!IsEditing && source is LibrarySheet library && sync.TokenWithMySheet(library.Id) is string tokenId)
            source = new TableSheet(sync, sheets, tokens, tokenId);

        CharacterSheet sheet = source.Sheet;
        if (sheet == null)
        {
            if (IsEditing) sheets.Announce("Essa ficha não está mais aqui. A mudança não foi salva.");
            Close();
            return;
        }
        if (IsEditing) return;

        nameText.SetText(sheet.Name);
        infoText.SetText(SheetText.HeaderInfo(sheet, source is TableSheet));
        source.ShowPortrait(portrait);
        view.Show(sheet, source.CanUse);
        ShowActions(sheet);
    }

    void OnResourceChanged(int index, int value)
    {
        CharacterSheet before = source.Sheet;
        CharacterSheet edited = SheetSerializer.Copy(before);
        if (index == SheetView.HpIndex) edited.Hp = value;
        else edited.Resources[index].Current = value;
        source.Save(before, edited, null);
    }

    void OnRollClicked(int index)
    {
        CharacterSheet sheet = source.Sheet;
        chat.Roll(SheetText.RollOf(sheet, sheet.Rolls[index]), source is TableSheet table && table.IsHidden);
    }
}
