using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using TMPro;


public class TokenInfoPanel : MonoBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] PlayerRoster roster;
    [SerializeField] MapFog fog;
    [SerializeField] GameObject panel;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text hpText;
    [SerializeField] TMP_Text ownerText;
    [SerializeField] TMP_Dropdown ownerDropdown;
    [SerializeField] TMP_InputField amountField;
    [SerializeField] GameObject[] hpControls;
    [SerializeField] GameObject hideButton;
    [SerializeField] TMP_Text hideButtonLabel;

    [SerializeField] TMP_Text visionText;
    [SerializeField] GameObject visionControls;
    [SerializeField] TMP_InputField nearField;
    [SerializeField] TMP_InputField angleField;
    [SerializeField] TMP_InputField rangeField;

    [SerializeField] SheetSync sync;
    [SerializeField] SheetPanel sheetPanel;
    [SerializeField] GameObject sheetButton;
    [SerializeField] TMP_Text sheetButtonLabel;

    readonly List<string> ownerOptions = new List<string>();
    readonly List<string> optionLabels = new List<string>();

    void Awake()
    {
        amountField.contentType = TMP_InputField.ContentType.IntegerNumber;
        nearField.contentType = TMP_InputField.ContentType.DecimalNumber;
        angleField.contentType = TMP_InputField.ContentType.DecimalNumber;
        rangeField.contentType = TMP_InputField.ContentType.DecimalNumber;
    }

    void OnEnable()
    {
        tokens.SelectionChanged += Refresh;
        tokens.TokenChanged += OnTokenChanged;
        tokens.PermissionsChanged += Refresh;
        roster.Changed += Refresh;
        sync.Changed += Refresh;
        ownerDropdown.onValueChanged.AddListener(OnOwnerChose);
        nearField.onEndEdit.AddListener(OnVisionEdited);
        angleField.onEndEdit.AddListener(OnVisionEdited);
        rangeField.onEndEdit.AddListener(OnVisionEdited);
        Refresh();
    }

    void OnDisable()
    {
        tokens.SelectionChanged -= Refresh;
        tokens.TokenChanged -= OnTokenChanged;
        tokens.PermissionsChanged -= Refresh;
        roster.Changed -= Refresh;
        sync.Changed -= Refresh;
        ownerDropdown.onValueChanged.RemoveListener(OnOwnerChose);
        nearField.onEndEdit.RemoveListener(OnVisionEdited);
        angleField.onEndEdit.RemoveListener(OnVisionEdited);
        rangeField.onEndEdit.RemoveListener(OnVisionEdited);
    }

    void OnTokenChanged(TokenView token)
    {
        foreach (TokenView selected in tokens.Selection)
        {
            if (token != selected) continue;
            Refresh();
            return;
        }
    }

    void Refresh()
    {
        TokenView token = tokens.Selected;
        panel.SetActive(token != null);
        if (token == null) return;

        int real = tokens.SelectedTokenCount;
        int marks = tokens.Selection.Count - real;
        bool single = real == 1 && marks == 0;
        ownerText.gameObject.SetActive(single);
        visionText.gameObject.SetActive(single);
        bool hasSheet = single && sync.SheetOf(token.Data.id) != null;
        sheetButton.SetActive(hasSheet || (single && tokens.CanManageTokens));
        sheetButtonLabel.text = hasSheet ? "Abrir ficha" : "Criar ficha";
        if (!single)
        {
            if (real > 0) RefreshMany(real, marks);
            else RefreshMarks(token, marks);
            return;
        }

        TokenData data = token.Data;
        nameText.text = data.displayName;
        hpText.text = $"Vida: {data.hp} / {data.maxHp}";
        bool canEditHp = tokens.CanEditHpLocally(data);
        foreach(GameObject control in hpControls)
            control.SetActive(canEditHp);

        string ownerName = roster.NameOf(data.ownerId);
        ownerText.text = string.IsNullOrEmpty(data.ownerId) ? "Sem dono"
            : ownerName.Length > 0 ? $"Dono: {ownerName}" : "Dono: fora da mesa";

        bool canAssign = tokens.CanManageTokens && roster.IsSpawned;
        ownerDropdown.gameObject.SetActive(canAssign);
        hideButton.SetActive(tokens.CanManageTokens);
        hideButtonLabel.text = data.hidden ? "Revelar aos jogadores" : "Esconder dos jogadores";
        if (canAssign) RefreshOwnerOption(data.ownerId);
        RefreshVision(data);
    }

    void RefreshMarks(TokenView mark, int marks)
    {
        nameText.text = marks == 1 ? mark.Data.displayName : $"{marks} marcas de chegada";
        hpText.text = marks == 1 ? "Chega aqui quando você levar o grupo" : "Chegam aqui quando você levar o grupo";
        foreach (GameObject control in hpControls) control.SetActive(false);
        ownerDropdown.gameObject.SetActive(false);
        visionControls.SetActive(false);
        hideButton.SetActive(false);
    }

    void RefreshMany(int real, int marks)
    {
        string count = real == 1 ? "1 token" : $"{real} tokens";
        nameText.text = marks == 0 ? $"{count} escolhidos" : marks == 1 ? $"{count} e 1 marca" : $"{count} e {marks} marcas";
        hpText.text = marks == 0 ? "Dano e cura valem para todos" : "Dano e cura não valem para as marcas";
        foreach (GameObject control in hpControls) control.SetActive(true);
        ownerDropdown.gameObject.SetActive(false);
        visionControls.SetActive(false);
        hideButton.SetActive(true);
        hideButtonLabel.text = AllHidden() ? "Revelar aos jogadores" : "Esconder dos jogadores";
    }

    bool AllHidden()
    {
        foreach (TokenView token in tokens.Selection)
            if (!token.IsMark && !token.Data.hidden) return false;
        return true;
    }

    void RefreshVision(TokenData data)
    {
        TokenVision defaults = fog.DefaultVision;
        TokenVision vision = TokenVision.Resolve(data.visionNear, data.visionAngle, data.visionRange, defaults);
        visionText.text = $"Visão: {vision.Near:0.#} m em volta e cone de {vision.Angle:0.#}° até {vision.Range:0.#} m";

        bool canEdit = tokens.CanManageTokens;
        visionControls.SetActive(canEdit);
        if (!canEdit) return;

        ShowVisionValue(nearField, data.visionNear, defaults.Near);
        ShowVisionValue(angleField, data.visionAngle, defaults.Angle);
        ShowVisionValue(rangeField, data.visionRange, defaults.Range);
    }

    static void ShowVisionValue(TMP_InputField field, float own, float fallback)
    {
        if (field.placeholder is TMP_Text hint) hint.text = $"{fallback:0.#}";
        if (field.isFocused) return;
        field.SetTextWithoutNotify(own >= 0f ? $"{own:0.#}" : "");
    }

    void OnVisionEdited(string _)
    {
        TokenView token = tokens.Selected;
        if (token == null) return;

        if (TokenVision.TryParse(nearField.text, out float near)
            && TokenVision.TryParse(angleField.text, out float angle)
            && TokenVision.TryParse(rangeField.text, out float range))
        {
            tokens.SetVision(token, near, angle, range);
        }
        Refresh();
    }

    void RefreshOwnerOption(string currentOwner)
    {
        ownerOptions.Clear();
        optionLabels.Clear();
        ownerOptions.Add("");
        optionLabels.Add("Sem dono");

        int selectedIndex = 0;
        for(int i = 0; i < roster.Count; i++)
        {
            PlayerEntry entry = roster[i];
            if (entry.ClientId == NetworkManager.ServerClientId) continue;

            string id = entry.PlayerId.ToString();
            if (id == currentOwner) selectedIndex = ownerOptions.Count;
            ownerOptions.Add(id);
            optionLabels.Add(entry.Name.ToString());
        }

        ownerDropdown.ClearOptions();
        ownerDropdown.AddOptions(optionLabels);
        ownerDropdown.SetValueWithoutNotify(selectedIndex);
    }

    void OnOwnerChose(int index)
    {
        if (index < 0 || index >= ownerOptions.Count) return;
        tokens.SetOwner(tokens.Selected, ownerOptions[index]);
    }

    public void ApplyDamage() => ChangeHp(-1);
    public void ApplyHealing() => ChangeHp(+1);

    void ChangeHp(int direction)
    {
        if (tokens.Selected == null) return;
        if (!int.TryParse(amountField.text, out int amount) || amount <= 0) return;

        tokens.ChangeSelectedHp(amount * direction);
        amountField.text = "";
    }

    public void OpenSheet()
    {
        TokenView token = tokens.Selected;
        if (token == null || !sheetPanel.CanLeave()) return;

        bool isNew = sync.SheetOf(token.Data.id) == null;
        if (isNew) tokens.CreateSheet(token);
        sheetPanel.OpenToken(token.Data.id);
        if (isNew) sheetPanel.Edit();
    }

    public void ToggleHidden()
    {
        if (tokens.Selected != null) tokens.SetSelectedHidden(!AllHidden());
    }
}
