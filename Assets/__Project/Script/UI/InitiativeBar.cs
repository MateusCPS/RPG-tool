using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InitiativeBar : MonoBehaviour
{
    [SerializeField] InitiativeSync initiative;
    [SerializeField] TokenManager tokens;
    [SerializeField] ImageService images;
    [SerializeField] TableCameraController cameraController;
    [SerializeField] PanelWindow combatWindow;
    [SerializeField] GameObject panel;

    [Header("Ordem")]
    [SerializeField] TMP_Text roundText;
    [SerializeField] GameObject masterTurnLabel;
    [SerializeField] ScrollRect scroll;
    [SerializeField] LayoutElement scrollSize;
    [SerializeField] float maxWidth = 780f;
    [SerializeField] InitiativeCard cardTemplate;

    [Header("Controles do mestre")]
    [SerializeField] GameObject controls;
    [SerializeField] GameObject emptyHint;
    [SerializeField] Button backButton;
    [SerializeField] Button nextButton;
    [SerializeField] TMP_Text nextLabel;
    [SerializeField] TMP_InputField valueField;
    [SerializeField] Button addButton;
    [SerializeField] TMP_Text addLabel;
    [SerializeField] Button removeButton;

    readonly List<InitiativeCard> cards = new List<InitiativeCard>();
    bool dirty = true;
    bool combatWindowOpen;
    string scrolledTo = "";

    void OnEnable()
    {
        initiative.Changed += MarkDirty;
        tokens.CombatChanged += MarkDirty;
        tokens.SelectionChanged += MarkDirty;
        tokens.PermissionsChanged += MarkDirty;
        combatWindow.VisibilityChanged += OnCombatWindowChanged;
        valueField.onValueChanged.AddListener(OnFieldChanged);
        valueField.onSubmit.AddListener(OnFieldSubmit);
        combatWindowOpen = combatWindow.isActiveAndEnabled;
        dirty = true;
    }

    void OnDisable()
    {
        initiative.Changed -= MarkDirty;
        tokens.CombatChanged -= MarkDirty;
        tokens.SelectionChanged -= MarkDirty;
        tokens.PermissionsChanged -= MarkDirty;
        combatWindow.VisibilityChanged -= OnCombatWindowChanged;
        valueField.onValueChanged.RemoveListener(OnFieldChanged);
        valueField.onSubmit.RemoveListener(OnFieldSubmit);
    }

    void MarkDirty() => dirty = true;

    void OnFieldChanged(string _) => dirty = true;

    void OnCombatWindowChanged(bool open)
    {
        combatWindowOpen = open;
        dirty = true;
    }

    void LateUpdate()
    {
        if (!dirty) return;
        dirty = false;
        Refresh();
    }

    void Refresh()
    {
        InitiativeState state = initiative.Shown;
        bool master = tokens.CanManageTokens;
        bool empty = state.Entries.Length == 0;

        bool visible = !empty || (master && tokens.CombatActive && combatWindowOpen);
        panel.SetActive(visible);
        if (!visible) return;

        roundText.SetText("{0}", state.Round);
        masterTurnLabel.SetActive(state.MasterTurn);
        emptyHint.SetActive(empty);
        scroll.gameObject.SetActive(!empty);
        controls.SetActive(master);
        if (master) RefreshControls(state);
        ShowCards(state);
        FitCards(state);
    }

    void RefreshControls(InitiativeState state)
    {
        int last = state.Entries.Length - 1;
        backButton.interactable = state.Turn > 0;
        nextButton.interactable = last >= 0;
        nextLabel.SetText(state.Turn < 0 ? "Começar" : state.Turn == last ? "Nova rodada" : "Próximo");

        int chosen = tokens.SelectedTokenCount;
        int listed = 0;
        foreach (TokenView token in tokens.Selection)
            if (!token.IsMark && initiative.Contains(token.Data.id)) listed++;

        string verb = listed > 0 && listed == chosen ? "Mudar" : "Adicionar";
        addLabel.SetText(chosen > 1 ? $"{verb} {chosen}" : verb);
        addButton.interactable = initiative.CanAdd(valueField.text);
        removeButton.interactable = listed > 0;
    }

    void ShowCards(InitiativeState state)
    {
        while (cards.Count < state.Entries.Length) cards.Add(Instantiate(cardTemplate, scroll.content));

        for (int i = 0; i < cards.Count; i++)
        {
            bool used = i < state.Entries.Length;
            cards[i].gameObject.SetActive(used);
            if (!used) continue;

            InitiativeEntry entry = state.Entries[i];
            cards[i].Show(entry, i == state.Turn, IsSelected(entry.Id), OnCardClicked);
            ShowImage(cards[i], entry.ImageHash);
        }
    }

    bool IsSelected(string tokenId)
    {
        foreach (TokenView token in tokens.Selection)
            if (!token.IsMark && token.Data.id == tokenId) return true;
        return false;
    }

    void ShowImage(InitiativeCard card, string hash)
    {
        if (card.ImageHash == hash) return;

        card.SetImage(hash, null);
        if (hash.Length == 0) return;

        images.Get(hash, texture =>
        {
            if (card != null && texture != null && card.ImageHash == hash) card.SetImage(hash, texture);
        }, false);
    }

    void FitCards(InitiativeState state)
    {
        if (state.Entries.Length == 0) return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        float width = scroll.content.rect.width;
        float view = Mathf.Min(width, maxWidth);
        scrollSize.preferredWidth = view;
        if (state.TurnId == scrolledTo) return;

        scrolledTo = state.TurnId;
        if (state.Turn < 0 || width <= view) return;

        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)panel.transform);
        float center = cards[state.Turn].transform.localPosition.x;
        scroll.horizontalNormalizedPosition = Mathf.Clamp01((center - view * 0.5f) / (width - view));
    }

    void OnCardClicked(InitiativeCard card)
    {
        TokenView token = tokens.FindOnScreen(card.TokenId);
        if (token == null) return;

        tokens.Select(token);
        cameraController.CenterOn(token.transform.position);
    }

    public void PassTurn()
    {
        initiative.Next();
        LetGoOfButton();
    }

    public void GoBack()
    {
        initiative.Back();
        LetGoOfButton();
    }

    public void AddSelected()
    {
        string text = valueField.text;
        if (!initiative.CanAdd(text)) return;

        valueField.text = "";
        initiative.AddSelected(text);
        LetGoOfButton();
    }

    public void RemoveSelected()
    {
        initiative.RemoveSelected();
        LetGoOfButton();
    }

    void OnFieldSubmit(string text)
    {
        if (!string.IsNullOrWhiteSpace(text)) AddSelected();
    }

    static void LetGoOfButton()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}
