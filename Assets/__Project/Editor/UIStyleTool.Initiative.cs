using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static partial class UIStyleTool
{
    const float InitiativeTop = -124f;
    const float CardWidth = 84f;
    const float CardHeight = 104f;
    const float PortraitSize = 60f;
    const float ControlsWidth = 252f;
    static readonly Color TurnGold = new Color32(255, 200, 60, 255);
    static readonly Color TurnInk = new Color32(34, 26, 4, 255);
    static readonly Color BadgeColor = new Color32(16, 16, 20, 235);

    [MenuItem("Tools/Mesa Virtual/Montar iniciativa")]
    static void SetupInitiative()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        Canvas canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;
        var tableSync = Object.FindAnyObjectByType<TableSync>(FindObjectsInactive.Include);
        var tokens = Object.FindAnyObjectByType<TokenManager>(FindObjectsInactive.Include);
        var visibility = Object.FindAnyObjectByType<TokenVisibility>(FindObjectsInactive.Include);
        var roster = Object.FindAnyObjectByType<PlayerRoster>(FindObjectsInactive.Include);
        var images = Object.FindAnyObjectByType<ImageService>(FindObjectsInactive.Include);
        var saves = Object.FindAnyObjectByType<TableSaveService>(FindObjectsInactive.Include);
        var grid = Object.FindAnyObjectByType<TableGrid>(FindObjectsInactive.Include);
        var cam = Object.FindAnyObjectByType<TableCameraController>(FindObjectsInactive.Include);
        var combatBar = Object.FindAnyObjectByType<CombatBar>(FindObjectsInactive.Include);
        PanelWindow combatWindow = combatBar != null ? combatBar.GetComponent<PanelWindow>() : null;
        var material = AssetDatabase.LoadAssetAtPath<Material>(FogMaterialPath);
        if (canvas == null || tableSync == null || tokens == null || visibility == null || roster == null || images == null
            || saves == null || grid == null || cam == null || combatWindow == null || material == null)
        {
            Debug.LogError("UIStyleTool: falta alguma peça da mesa na cena (Canvas, TableSync, TokenManager, TokenVisibility, "
                + "PlayerRoster, ImageService, TableSaveService, TableGrid, câmera, barra de combate ou HighLightMaterial).");
            return;
        }

        Undo.SetCurrentGroupName("Montar iniciativa");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        var sync = GetOrAddComponent<InitiativeSync>(tableSync.gameObject);
        SetReference(sync, "tokens", tokens);
        SetReference(sync, "visibility", visibility);
        SetReference(sync, "roster", roster);
        SetReference(saves, "initiative", sync);
        SetReference(combatBar, "initiative", sync);

        RectTransform barRoot = FindOrCreateChild(root, "Initiative", typeof(InitiativeBar), typeof(TurnNotice));
        StretchToCanvas(barRoot);
        PlaceBehindDialogs(root, barRoot);
        var bar = barRoot.GetComponent<InitiativeBar>();

        RectTransform window = InitiativeWindow(barRoot);
        RectTransform round = RoundColumn(window, out TMP_Text roundText, out GameObject masterTurn);
        ScrollRect scroll = CardStrip(window, out LayoutElement scrollSize);
        InitiativeCard template = CardTemplate(scroll.content);
        Transform hint = CreateText(window, "EmptyHint",
            "Escolha os tokens na mesa e clique em Adicionar.\nCampo vazio rola 1d20. Também vale 15 ou 1d20+3.", 15, false);
        SecondaryText(hint, true);
        FixedWidth(hint, 350f);

        RectTransform controls = FindOrCreateChild(window, "Controls", typeof(VerticalLayoutGroup));
        var column = controls.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(column, "Controles da iniciativa");
        column.spacing = 6f;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        FixedWidth(controls, ControlsWidth);

        RectTransform turnRow = InitiativeRow(controls, "TurnRow", 46f);
        Transform backButton = CreateButton(turnRow, "BackButton", "Voltar");
        Transform nextButton = CreateButton(turnRow, "NextButton", "Próximo");
        StyleButton(backButton, ButtonNormal, ButtonHighlighted, 46, 16, "Voltar");
        StyleButton(nextButton, AccentNormal, AccentHighlighted, 46, 20, "Próximo");
        FixedWidth(backButton, 72f);

        RectTransform addRow = InitiativeRow(controls, "AddRow", 40f);
        Transform field = CreateInput(addRow, "ValueField");
        StyleDarkInput(field, "1d20");
        SetPreferredHeight(field, 40f);
        WidthOverText(field, 86f);
        var input = field.GetComponent<TMP_InputField>();
        Undo.RecordObject(input, "Campo da iniciativa");
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = 20;
        input.richText = false;
        input.SetGlobalPointSize(17f);
        Transform addButton = CreateButton(addRow, "AddButton", "Adicionar");
        Transform removeButton = CreateButton(addRow, "RemoveButton", "Tirar");
        StyleButton(addButton, ButtonNormal, ButtonHighlighted, 40, 16, "Adicionar");
        StyleButton(removeButton, ButtonNormal, ButtonHighlighted, 40, 16, "Tirar");
        FixedWidth(removeButton, 54f);

        MoveTo(backButton, turnRow, 0);
        MoveTo(nextButton, turnRow, 1);
        MoveTo(field, addRow, 0);
        MoveTo(addButton, addRow, 1);
        MoveTo(removeButton, addRow, 2);
        MoveTo(turnRow, controls, 0);
        MoveTo(addRow, controls, 1);
        Transform[] order = { round, scroll.transform, hint, controls };
        for (int i = 0; i < order.Length; i++) MoveTo(order[i], window, i);

        WireClick(backButton, new UnityAction(bar.GoBack));
        WireClick(nextButton, new UnityAction(bar.PassTurn));
        WireClick(addButton, new UnityAction(bar.AddSelected));
        WireClick(removeButton, new UnityAction(bar.RemoveSelected));

        SetReference(bar, "initiative", sync);
        SetReference(bar, "tokens", tokens);
        SetReference(bar, "images", images);
        SetReference(bar, "cameraController", cam);
        SetReference(bar, "combatWindow", combatWindow);
        SetReference(bar, "panel", window.gameObject);
        SetReference(bar, "roundText", roundText);
        SetReference(bar, "masterTurnLabel", masterTurn);
        SetReference(bar, "scroll", scroll);
        SetReference(bar, "scrollSize", scrollSize);
        SetReference(bar, "cardTemplate", template);
        SetReference(bar, "controls", controls.gameObject);
        SetReference(bar, "emptyHint", hint.gameObject);
        SetReference(bar, "backButton", backButton.GetComponent<Button>());
        SetReference(bar, "nextButton", nextButton.GetComponent<Button>());
        SetReference(bar, "nextLabel", nextButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(bar, "valueField", input);
        SetReference(bar, "addButton", addButton.GetComponent<Button>());
        SetReference(bar, "addLabel", addButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(bar, "removeButton", removeButton.GetComponent<Button>());

        var windows = new List<PanelWindow>();
        AddWindow(root, canvas, "InitiativeWindow", "initiative", false, windows);
        foreach (PanelWindow added in windows) AddToLayoutReset(added);

        SetupTurnNotice(barRoot, sync);
        SetupTurnMarker(sync, tokens, grid, material);

        float below = InitiativeTop - CardHeight - 16f - 8f;
        PlaceTop(Find(root, "MoveNotice"), below);
        PlaceTop(Find(root, "ReportFeedback"), below - 44f);
        PlaceTop(Find(root, "SaveNoticeText"), below - 88f);

        RoundCorners(barRoot);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: iniciativa montada.");
    }

    static RectTransform InitiativeWindow(Transform parent)
    {
        RectTransform window = FindOrCreateChild(parent, "InitiativeWindow",
            typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        GetOrAddComponent<Canvas>(window.gameObject);
        GetOrAddComponent<GraphicRaycaster>(window.gameObject);
        TintImage(window, PanelColor, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"));

        Undo.RecordObject(window, "Faixa da iniciativa");
        window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 1f);
        window.anchoredPosition = new Vector2(0f, InitiativeTop);
        window.localScale = Vector3.one;

        var layout = window.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Faixa da iniciativa");
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        SetPreferredHeight(window, CardHeight + 16f);

        var fitter = window.GetComponent<ContentSizeFitter>();
        Undo.RecordObject(fitter, "Faixa da iniciativa");
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return window;
    }

    static RectTransform InitiativeRow(Transform parent, string name, float height)
    {
        RectTransform row = ButtonRow(parent, name);
        SetPreferredHeight(row, height);
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Linha da iniciativa");
        layout.spacing = 6f;
        layout.childForceExpandWidth = false;
        return row;
    }

    static RectTransform RoundColumn(Transform window, out TMP_Text number, out GameObject masterTurn)
    {
        RectTransform round = FindOrCreateChild(window, "Round", typeof(VerticalLayoutGroup));
        var layout = round.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(layout, "Rodada");
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        FixedWidth(round, 66f);

        TMP_Text title = CenteredText(round, "Title", "Rodada", 14, false, ChatSecondary);
        number = CenteredText(round, "Number", "1", 32, true, TextColor);
        TMP_Text turn = CenteredText(round, "MasterTurn", "Vez do\nmestre", 14, true, TurnGold);
        MoveTo(title.transform, round, 0);
        MoveTo(number.transform, round, 1);
        MoveTo(turn.transform, round, 2);
        masterTurn = turn.gameObject;
        Deactivate(masterTurn);
        return round;
    }

    static ScrollRect CardStrip(Transform window, out LayoutElement size)
    {
        RectTransform strip = FindOrCreateChild(window, "Cards", typeof(ScrollRect), typeof(LayoutElement));
        RectTransform viewport = FindOrCreateChild(strip, "Viewport", typeof(RectMask2D));
        RectTransform content = FindOrCreateChild(viewport, "Content", typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));

        Undo.RecordObject(viewport, "Cartões");
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = viewport.offsetMax = Vector2.zero;

        Undo.RecordObject(content, "Cartões");
        content.anchorMin = Vector2.zero;
        content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 0.5f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        var layout = content.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Cartões");
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        var fitter = content.GetComponent<ContentSizeFitter>();
        Undo.RecordObject(fitter, "Cartões");
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        var scroll = strip.GetComponent<ScrollRect>();
        Undo.RecordObject(scroll, "Cartões");
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = true;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;

        size = strip.GetComponent<LayoutElement>();
        Undo.RecordObject(size, "Cartões");
        size.preferredWidth = CardWidth * 4f;
        size.preferredHeight = CardHeight;
        return scroll;
    }

    static InitiativeCard CardTemplate(Transform content)
    {
        RectTransform item = FindOrCreateChild(content, "CardTemplate", typeof(Image), typeof(Button), typeof(LayoutElement), typeof(InitiativeCard));
        TintImage(item, ButtonNormal, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));
        var background = item.GetComponent<Image>();
        var button = item.GetComponent<Button>();
        Undo.RecordObject(button, "Cartão");
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.normalColor = colors.selectedColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        button.colors = colors;
        var size = item.GetComponent<LayoutElement>();
        Undo.RecordObject(size, "Cartão");
        size.preferredWidth = CardWidth;
        size.preferredHeight = CardHeight;

        RectTransform frame = CardPart(item, "Frame", PortraitSize + 8f, PortraitSize + 8f, 3f, typeof(Image));
        PlainColor(frame, TurnGold);
        RectTransform placeholder = CardPart(item, "Placeholder", PortraitSize, PortraitSize, 7f, typeof(Image));
        PlainColor(placeholder, ButtonHighlighted);
        TMP_Text initial = CenteredText(placeholder, "Initial", "T", 30, true, TextColor);
        Fill(initial.rectTransform);
        RectTransform portrait = CardPart(item, "Portrait", PortraitSize, PortraitSize, 7f, typeof(RawImage));
        var image = portrait.GetComponent<RawImage>();
        Undo.RecordObject(image, "Retrato");
        image.raycastTarget = false;
        image.enabled = false;

        RectTransform badge = CardPart(item, "Badge", 32f, 22f, 4f, typeof(Image));
        Undo.RecordObject(badge, "Valor");
        badge.anchoredPosition = new Vector2(-(PortraitSize - 32f) * 0.5f - 6f, -4f);
        PlainColor(badge, BadgeColor);
        TMP_Text value = CenteredText(badge, "Value", "15", 16, true, TextColor);
        Fill(value.rectTransform);

        RectTransform tag = CardPart(item, "TurnTag", PortraitSize, 18f, 7f + PortraitSize - 18f, typeof(Image));
        PlainColor(tag, TurnGold);
        TMP_Text tagText = CenteredText(tag, "Text", "Vez", 14, true, TurnInk);
        Fill(tagText.rectTransform);

        TMP_Text label = ChatText(item, "Name", "Thorin", 14, false);
        TMP_Text info = ChatText(item, "Info", "escondido", 12, false);
        PlaceOnCard(label.rectTransform, CardWidth - 8f, 17f, 71f);
        PlaceOnCard(info.rectTransform, CardWidth - 8f, 14f, 87f);
        foreach (TMP_Text text in new[] { label, info })
        {
            Undo.RecordObject(text, "Textos do cartão");
            text.alignment = TextAlignmentOptions.Center;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }
        info.color = ChatSecondary;

        Transform[] order = { frame, placeholder, portrait, badge, tag, label.transform, info.transform };
        for (int i = 0; i < order.Length; i++) MoveTo(order[i], item, i);

        var card = item.GetComponent<InitiativeCard>();
        SetReference(card, "button", button);
        SetReference(card, "background", background);
        SetReference(card, "valueText", value);
        SetReference(card, "nameText", label);
        SetReference(card, "infoText", info);
        SetReference(card, "portrait", image);
        SetReference(card, "placeholder", placeholder.GetComponent<Image>());
        SetReference(card, "initialText", initial);
        SetReference(card, "frame", frame.gameObject);
        SetReference(card, "turnTag", tag.gameObject);
        SetReference(card, "turnText", tagText);
        Deactivate(item.gameObject);
        return card;
    }

    static void SetupTurnNotice(Transform barRoot, InitiativeSync sync)
    {
        RectTransform notice = FindOrCreateChild(barRoot, "TurnNoticePanel", typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        TintImage(notice, WindowColor, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"));
        var image = notice.GetComponent<Image>();
        Undo.RecordObject(image, "Aviso de vez");
        image.raycastTarget = false;

        Undo.RecordObject(notice, "Aviso de vez");
        notice.anchorMin = notice.anchorMax = notice.pivot = new Vector2(0.5f, 1f);
        notice.anchoredPosition = new Vector2(0f, InitiativeTop - CardHeight - 16f - 56f);
        notice.localScale = Vector3.one;

        var layout = notice.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Aviso de vez");
        layout.padding = new RectOffset(28, 28, 10, 12);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        var fitter = notice.GetComponent<ContentSizeFitter>();
        Undo.RecordObject(fitter, "Aviso de vez");
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMP_Text label = ChatText(notice, "Text", "Sua vez: Thorin", 34, false);
        Undo.RecordObject(label, "Aviso de vez");
        label.fontStyle = FontStyles.Bold;
        label.color = TurnGold;

        var turnNotice = barRoot.GetComponent<TurnNotice>();
        SetReference(turnNotice, "initiative", sync);
        SetReference(turnNotice, "panel", notice.gameObject);
        SetReference(turnNotice, "label", label);
    }

    static void SetupTurnMarker(InitiativeSync sync, TokenManager tokens, TableGrid grid, Material material)
    {
        var marker = Object.FindAnyObjectByType<TurnMarker>(FindObjectsInactive.Include);
        if (marker == null)
        {
            var markerObject = new GameObject("TurnMarker");
            Undo.RegisterCreatedObjectUndo(markerObject, "Criar TurnMarker");
            marker = Undo.AddComponent<TurnMarker>(markerObject);
        }
        SetReference(marker, "initiative", sync);
        SetReference(marker, "tokens", tokens);
        SetReference(marker, "grid", grid);
        SetReference(marker, "template", material);
    }

    static RectTransform CardPart(Transform card, string name, float width, float height, float top, System.Type graphic)
    {
        RectTransform part = FindOrCreateChild(card, name, graphic);
        PlaceOnCard(part, width, height, top);
        return part;
    }

    static void PlaceOnCard(RectTransform part, float width, float height, float top)
    {
        Undo.RecordObject(part, "Cartão");
        part.anchorMin = part.anchorMax = part.pivot = new Vector2(0.5f, 1f);
        part.anchoredPosition = new Vector2(0f, -top);
        part.sizeDelta = new Vector2(width, height);
        part.localScale = Vector3.one;
    }

    static void PlainColor(Transform target, Color color)
    {
        var image = target.GetComponent<Image>();
        Undo.RecordObject(image, "Cor");
        image.color = color;
        image.raycastTarget = false;
    }

    static void Fill(RectTransform rect)
    {
        Undo.RecordObject(rect, "Ocupar tudo");
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static TMP_Text CenteredText(Transform parent, string name, string content, float size, bool bold, Color color)
    {
        var text = CreateText(parent, name, content, size, bold).GetComponent<TMP_Text>();
        Undo.RecordObject(text, "Texto");
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        return text;
    }

    static void WidthOverText(Transform target, float width)
    {
        FixedWidth(target, width);
        var element = target.GetComponent<LayoutElement>();
        Undo.RecordObject(element, "Largura");
        element.layoutPriority = 2;
    }
}
