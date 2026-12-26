using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static partial class UIStyleTool
{
    const float ChatWidth = 340f;
    const float ChatHeight = 480f;
    const float ChatMargin = 16f;
    const float ChatScrollbarWidth = 10f;
    static readonly Color ChatSecondary = new Color32(170, 170, 180, 255);
    static readonly int[] ChatDice = { 4, 6, 8, 10, 12, 20, 100 };

    [MenuItem("Tools/Mesa Virtual/Montar chat")]
    static void SetupChat()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        Canvas canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;
        var tableSync = Object.FindAnyObjectByType<TableSync>(FindObjectsInactive.Include);
        var roster = Object.FindAnyObjectByType<PlayerRoster>(FindObjectsInactive.Include);
        var session = Object.FindAnyObjectByType<SessionService>(FindObjectsInactive.Include);
        if (canvas == null || tableSync == null || roster == null || session == null)
        {
            Debug.LogError("UIStyleTool: Canvas, TableSync, PlayerRoster ou SessionService não encontrados.");
            return;
        }

        Undo.SetCurrentGroupName("Montar chat");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        var sync = GetOrAddComponent<ChatSync>(tableSync.gameObject);
        SetReference(sync, "roster", roster);

        RectTransform chatRoot = FindOrCreateChild(root, "Chat", typeof(ChatPanel));
        StretchToCanvas(chatRoot);
        PlaceBehindDialogs(root, chatRoot);
        var panel = chatRoot.GetComponent<ChatPanel>();

        RectTransform window = FindOrCreateChild(chatRoot, "ChatWindow", typeof(Image), typeof(VerticalLayoutGroup));
        GetOrAddComponent<Canvas>(window.gameObject);
        GetOrAddComponent<GraphicRaycaster>(window.gameObject);
        StylePanel(window);
        PlaceInCorner(window, new Vector2(1f, 0f), new Vector2(-ChatMargin, ChatMargin), ChatWidth);
        window.sizeDelta = new Vector2(ChatWidth, ChatHeight);
        var windowLayout = window.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(windowLayout, "Janela do chat");
        windowLayout.childControlWidth = true;
        windowLayout.childControlHeight = true;
        windowLayout.childForceExpandWidth = true;
        windowLayout.childForceExpandHeight = false;

        Transform title = CreateText(window, "Title", "Chat e dados", 20, true);
        ScrollRect scroll = ChatList(window, out RectTransform content);
        ChatLine template = ChatLineTemplate(content);
        Transform hint = ChatHint(scroll.transform);

        Transform secretButton = CreateButton(window, "SecretButton", "Rolagem secreta: Não");
        StyleButton(secretButton, Color.white, new Color(0.85f, 0.85f, 0.85f, 1f), 36, 16, "Rolagem secreta: Não");
        var secretImage = secretButton.GetComponent<Image>();
        Undo.RecordObject(secretImage, "Rolagem secreta");
        secretImage.color = ButtonNormal;

        RectTransform diceRow = ButtonRow(window, "DiceRow");
        var diceLayout = diceRow.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(diceLayout, "Dados");
        diceLayout.spacing = 6f;
        SetPreferredHeight(diceRow, 40);
        for (int i = 0; i < ChatDice.Length; i++)
        {
            string label = "d" + ChatDice[i];
            Transform die = CreateButton(diceRow, "Die" + ChatDice[i], label);
            StyleButton(die, ButtonNormal, ButtonHighlighted, 40, 15, label);
            WireIntClick(die, new UnityAction<int>(panel.RollDie), ChatDice[i]);
            MoveTo(die, diceRow, i);
        }

        RectTransform inputRow = FindOrCreateChild(window, "InputRow", typeof(HorizontalLayoutGroup));
        Transform field = ChatInput(inputRow);
        Transform sendButton = CreateButton(inputRow, "SendButton", "Enviar");
        StyleButton(sendButton, AccentNormal, AccentHighlighted, 44, 16, "Enviar");
        FixedWidth(sendButton, 76f);
        MoveTo(field, inputRow, 0);
        MoveTo(sendButton, inputRow, 1);

        Transform[] order = { title, scroll.transform, secretButton, diceRow, inputRow };
        for (int i = 0; i < order.Length; i++) MoveTo(order[i], window, i);

        WireClick(secretButton, new UnityAction(panel.ToggleSecret));
        WireClick(sendButton, new UnityAction(panel.SendField));

        SetReference(panel, "chat", sync);
        SetReference(panel, "session", session);
        SetReference(panel, "panel", window.gameObject);
        SetReference(panel, "scroll", scroll);
        SetReference(panel, "lineTemplate", template);
        SetReference(panel, "emptyHint", hint.gameObject);
        SetReference(panel, "field", field.GetComponent<TMP_InputField>());
        SetReference(panel, "secretImage", secretImage);
        SetReference(panel, "secretLabel", secretButton.GetComponentInChildren<TMP_Text>(true));

        var windows = new List<PanelWindow>();
        AddWindow(root, canvas, "ChatWindow", "chat", true, windows);
        foreach (PanelWindow added in windows)
        {
            var serialized = new SerializedObject(added);
            serialized.FindProperty("resizeHeight").boolValue = true;
            serialized.FindProperty("minSize").vector2Value = new Vector2(300f, 300f);
            serialized.ApplyModifiedProperties();
            AddToLayoutReset(added);
        }

        MoveBesideChat(Find(root, "PlayersList"));
        MoveBesideChat(Find(root, "MusicWindow"));

        RectTransform toolbar = FindOrCreateToolbar(root);
        RectTransform items = ToolbarItems(toolbar);
        var tooltip = Object.FindAnyObjectByType<ToolbarTooltip>(FindObjectsInactive.Include);
        Transform existing = items.Find("ChatButton");
        Transform musicButton = items.Find("MusicButton");
        int index = existing != null ? existing.GetSiblingIndex()
            : musicButton != null ? musicButton.GetSiblingIndex() + 1
            : items.childCount;
        ToolbarButton button = IconButton(items, "ChatButton", "dice-5", "Chat e dados", Window(root, "ChatWindow"), tooltip, index);
        WireClick(button.transform, new UnityAction(panel.TogglePanel));
        AddMasterOnly(toolbar, secretButton.gameObject);

        RoundCorners(window);
        RoundCorners(button.transform);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: chat montado.");
    }

    static void PlaceBehindDialogs(Transform root, Transform chatRoot)
    {
        Transform dialog = root.Find("TokenCreatePanel");
        if (dialog == null) { Warn("TokenCreatePanel"); return; }
        if (chatRoot.GetSiblingIndex() > dialog.GetSiblingIndex()) MoveTo(chatRoot, root, dialog.GetSiblingIndex());
    }

    static void MoveBesideChat(Transform target)
    {
        var rect = target as RectTransform;
        if (rect == null) { Warn("janela ao lado do chat"); return; }
        Undo.RecordObject(rect, "Ao lado do chat");
        rect.anchoredPosition = new Vector2(-(ChatMargin + ChatWidth + 12f), rect.anchoredPosition.y);
    }

    static ScrollRect ChatList(Transform window, out RectTransform content)
    {
        RectTransform list = TableList(window, out content);
        var size = list.GetComponent<LayoutElement>();
        Undo.RecordObject(size, "Conversa");
        size.minHeight = 100f;

        ScrollRect scroll = NarrowScrollbar(list);

        var layout = content.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(layout, "Conversa");
        layout.padding = new RectOffset(6, 2, 6, 6);
        layout.spacing = 4f;
        return scroll;
    }

    static ScrollRect NarrowScrollbar(Transform list)
    {
        var scroll = list.GetComponent<ScrollRect>();
        Undo.RecordObject(scroll, "Barra estreita");
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        RectTransform viewport = scroll.viewport;
        Undo.RecordObject(viewport, "Barra estreita");
        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.offsetMin = Vector2.zero;
        viewport.offsetMax = new Vector2(-ChatScrollbarWidth, 0f);

        Transform bar = list.Find("Scrollbar Vertical");
        if (bar is RectTransform barRect)
        {
            Undo.RecordObject(barRect, "Barra estreita");
            barRect.sizeDelta = new Vector2(ChatScrollbarWidth, 0f);
            TintImage(bar, Color.clear, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"));
            TintImage(bar.Find("Sliding Area/Handle"), ButtonHighlighted, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));
        }
        return scroll;
    }

    static ChatLine ChatLineTemplate(RectTransform content)
    {
        RectTransform item = FindOrCreateChild(content, "LineTemplate",
            typeof(Image), typeof(HorizontalLayoutGroup), typeof(ChatLine));
        var image = item.GetComponent<Image>();
        Undo.RecordObject(image, "Linha do chat");
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;
        image.color = ButtonNormal;
        image.raycastTarget = false;

        var row = item.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(row, "Linha do chat");
        row.padding = new RectOffset(10, 10, 5, 6);
        row.spacing = 8f;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        RectTransform texts = FindOrCreateChild(item, "Texts", typeof(VerticalLayoutGroup), typeof(LayoutElement));
        var column = texts.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(column, "Textos da linha");
        column.spacing = 1f;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        TakeRemainingWidth(texts);

        TMP_Text head = ChatText(texts, "Head", "Mateus · Ataque", 14, false);
        SecondaryText(head.transform, false);
        head.color = ChatSecondary;
        TMP_Text body = ChatText(texts, "Body", "1d20 + 5  [14] + 5", 17, true);
        MoveTo(head.transform, texts, 0);
        MoveTo(body.transform, texts, 1);

        TMP_Text total = ChatText(item, "Total", "19", 26, false);
        total.fontStyle = FontStyles.Bold;
        total.alignment = TextAlignmentOptions.Right;
        var totalSize = GetOrAddComponent<LayoutElement>(total.gameObject);
        Undo.RecordObject(totalSize, "Total");
        totalSize.minWidth = 40f;
        MoveTo(texts, item, 0);
        MoveTo(total.transform, item, 1);

        var line = item.GetComponent<ChatLine>();
        SetReference(line, "headText", head);
        SetReference(line, "bodyText", body);
        SetReference(line, "totalText", total);
        SetReference(line, "background", image);

        Deactivate(item.gameObject);
        return line;
    }

    static TMP_Text ChatText(Transform parent, string name, string content, float size, bool wrap)
    {
        var text = CreateText(parent, name, content, size, false).GetComponent<TMP_Text>();
        Undo.RecordObject(text, "Texto do chat");
        text.richText = false;
        text.parseCtrlCharacters = false;
        text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        return text;
    }

    static Transform ChatHint(Transform list)
    {
        Transform hint = CreateText(list, "EmptyHint",
            "Escreva uma mensagem ou uma rolagem:\n\n1d20+5\nAtaque: 1d20+5\n4d6kh3  (valem os 3 maiores)\n2d20kh1+5  (vantagem)\n2d20kl1+5  (desvantagem)", 15, false);
        SecondaryText(hint, true);
        var text = hint.GetComponent<TMP_Text>();
        Undo.RecordObject(text, "Dica do chat");
        text.alignment = TextAlignmentOptions.TopLeft;
        var rect = (RectTransform)hint;
        Undo.RecordObject(rect, "Dica do chat");
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(14f, 12f);
        rect.offsetMax = new Vector2(-14f, -12f);
        return hint;
    }

    static Transform ChatInput(RectTransform row)
    {
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Linha de escrever");
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        SetPreferredHeight(row, 44);

        Transform field = CreateInput(row, "MessageField");
        StyleDarkInput(field, "Mensagem ou 1d20+5");
        TakeRemainingWidth(field);
        var input = field.GetComponent<TMP_InputField>();
        Undo.RecordObject(input, "Campo do chat");
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = ChatRules.MaxLength;
        input.richText = false;
        input.SetGlobalPointSize(17f);
        return field;
    }

    static void TakeRemainingWidth(Transform target)
    {
        var element = GetOrAddComponent<LayoutElement>(target.gameObject);
        Undo.RecordObject(element, "Largura");
        element.layoutPriority = 2;
        element.preferredWidth = 0f;
        element.flexibleWidth = 1f;
    }
}
