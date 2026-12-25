using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class SheetPanel : MonoBehaviour
{
    [SerializeField] SheetService sheets;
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

    [Header("Editar")]
    [SerializeField] SheetEditor editor;
    [SerializeField] GameObject editRow;
    [SerializeField] ConfirmButton cancelConfirm;

    InputAction closeAction;
    ISheetSource source;
    CharacterSheet original;
    byte[] newPortrait;

    bool IsEditing => original != null;

    void Awake()
    {
        closeAction = new InputAction("Fechar", binding: "<Keyboard>/escape");
    }

    void OnEnable()
    {
        sheets.Changed += Refresh;
        view.ResourceChanged += OnResourceChanged;
        closeAction.performed += OnClosePressed;
        closeAction.Enable();
    }

    void OnDisable()
    {
        sheets.Changed -= Refresh;
        view.ResourceChanged -= OnResourceChanged;
        closeAction.performed -= OnClosePressed;
        closeAction.Disable();
    }

    void OnDestroy() => closeAction.Dispose();

    void Start() => panel.SetActive(source != null);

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

    public void Close()
    {
        source = null;
        original = null;
        panel.SetActive(false);
    }

    public void Edit()
    {
        original = source.Sheet;
        newPortrait = null;
        editor.Show(original);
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
        viewRow.SetActive(!IsEditing);
        infoText.gameObject.SetActive(!IsEditing);
        closeButton.SetActive(!IsEditing);
        editor.gameObject.SetActive(IsEditing);
        editRow.SetActive(IsEditing);
        portraitButton.SetActive(IsEditing);
    }

    void Refresh()
    {
        if (source == null) return;

        CharacterSheet sheet = source.Sheet;
        if (sheet == null)
        {
            Close();
            return;
        }
        if (IsEditing) return;

        nameText.SetText(sheet.Name);
        infoText.SetText(SheetText.HeaderInfo(sheet));
        source.ShowPortrait(portrait);
        view.Show(sheet, true, false);
    }

    void OnResourceChanged(int index, int value)
    {
        CharacterSheet before = source.Sheet;
        CharacterSheet edited = SheetSerializer.Copy(before);
        if (index == SheetView.HpIndex) edited.Hp = value;
        else edited.Resources[index].Current = value;
        source.Save(before, edited, null);
    }
}
