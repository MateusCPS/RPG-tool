using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static partial class UIStyleTool
{
    const float SheetHeight = 600f;
    const float SheetListWidth = 280f;
    const float SheetWidth = 420f;
    const float SheetGap = 8f;
    const float SheetLabelWidth = 108f;
    const float SheetOfferBottom = 84f;

    [MenuItem("Tools/Mesa Virtual/Montar personagens")]
    static void SetupSheets()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        Canvas canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;
        var notice = Object.FindAnyObjectByType<SaveNotice>(FindObjectsInactive.Include);
        var tokens = Object.FindAnyObjectByType<TokenManager>(FindObjectsInactive.Include);
        var chat = Object.FindAnyObjectByType<ChatPanel>(FindObjectsInactive.Include);
        var tokenInfo = Object.FindAnyObjectByType<TokenInfoPanel>(FindObjectsInactive.Include);
        var tableSync = Object.FindAnyObjectByType<TableSync>(FindObjectsInactive.Include);
        var visibility = Object.FindAnyObjectByType<TokenVisibility>(FindObjectsInactive.Include);
        var roster = Object.FindAnyObjectByType<PlayerRoster>(FindObjectsInactive.Include);
        if (canvas == null || notice == null || tokens == null || chat == null || tokenInfo == null
            || tableSync == null || visibility == null || roster == null)
        {
            Debug.LogError("UIStyleTool: falta alguma peça da mesa na cena (Canvas, SaveNotice, TokenManager, ChatPanel, "
                + "TokenInfoPanel, TableSync, TokenVisibility ou PlayerRoster).");
            return;
        }

        Undo.SetCurrentGroupName("Montar personagens");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        var sheets = Object.FindAnyObjectByType<SheetService>(FindObjectsInactive.Include);
        if (sheets == null)
        {
            var serviceObject = new GameObject("SheetService");
            Undo.RegisterCreatedObjectUndo(serviceObject, "Criar SheetService");
            sheets = Undo.AddComponent<SheetService>(serviceObject);
        }
        SetReference(notice, "sheets", sheets);

        var sync = GetOrAddComponent<SheetSync>(tableSync.gameObject);
        SetReference(sync, "tokens", tokens);
        SetReference(sync, "visibility", visibility);
        SetReference(sync, "roster", roster);
        SetReference(sync, "sheets", sheets);

        RectTransform sheetsRoot = FindOrCreateChild(root, "Sheets", typeof(SheetListPanel), typeof(SheetPanel), typeof(SheetOfferBar));
        StretchToCanvas(sheetsRoot);
        PlaceBehindDialogs(root, sheetsRoot);
        var listPanel = sheetsRoot.GetComponent<SheetListPanel>();
        var sheetPanel = sheetsRoot.GetComponent<SheetPanel>();

        RectTransform listWindow = SheetListWindow(sheetsRoot, listPanel);
        RectTransform sheetWindow = SheetWindow(sheetsRoot, sheetPanel);
        SetReference(listPanel, "sheets", sheets);
        SetReference(listPanel, "sheetPanel", sheetPanel);
        SetReference(listPanel, "sync", sync);
        SetReference(listPanel, "tokens", tokens);
        SetReference(sheetPanel, "sheets", sheets);
        SetReference(sheetPanel, "sync", sync);
        SetReference(sheetPanel, "tokens", tokens);
        SetReference(sheetPanel, "chat", chat);
        TokenSheetButton(root, tokenInfo, sheetPanel, sync);
        RectTransform offerBar = SheetOffers(sheetsRoot, sync, tokens, sheetPanel);

        SetupSheetWindow(root, canvas, "SheetListWindow", "sheets", new Vector2(240f, 340f));
        SetupSheetWindow(root, canvas, "SheetWindow", "sheet", new Vector2(360f, 300f));

        DrawPersonIcon();
        RectTransform toolbar = FindOrCreateToolbar(root);
        RectTransform items = ToolbarItems(toolbar);
        var tooltip = Object.FindAnyObjectByType<ToolbarTooltip>(FindObjectsInactive.Include);
        Transform existing = items.Find("SheetsButton");
        Transform tokenButton = items.Find("NewToken");
        int index = existing != null ? existing.GetSiblingIndex()
            : tokenButton != null ? tokenButton.GetSiblingIndex() + 1
            : items.childCount;
        ToolbarButton button = IconButton(items, "SheetsButton", "id-card", "Personagens", Window(root, "SheetListWindow"), tooltip, index);
        WireClick(button.transform, new UnityAction(listPanel.TogglePanel));

        RoundCorners(listWindow);
        RoundCorners(sheetWindow);
        RoundCorners(offerBar);
        RoundCorners(button.transform);
        TruncateBoldTexts(root);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: personagens montados.");
    }

    static RectTransform SheetListWindow(Transform parent, SheetListPanel panel)
    {
        RectTransform window = SheetBaseWindow(parent, "SheetListWindow", 16f, SheetListWidth);
        Transform title = CreateText(window, "Title", "Personagens", 20, true);

        RectTransform tabs = ButtonRow(window, "Tabs");
        SetSpacing(tabs, 6f);
        SetPreferredHeight(tabs, 36);
        Transform charactersTab = SheetTab(tabs, "CharactersTab", "Meus", panel, SheetKind.Character);
        Transform creaturesTab = SheetTab(tabs, "CreaturesTab", "NPCs e monstros", panel, SheetKind.Creature);
        var tabsLayout = tabs.GetComponent<HorizontalLayoutGroup>();
        tabsLayout.childForceExpandWidth = false;
        FixedWidth(charactersTab, 90f);

        RectTransform list = TableList(window, out RectTransform content);
        NarrowScrollbar(list);
        content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(8, 0, 8, 8);
        SheetListItem template = SheetItemTemplate(content);
        Transform hint = SheetHint(list);

        RectTransform buttons = SheetColumn(window, "Buttons", 8f);
        RectTransform place = SheetPlaceGroup(buttons, panel);
        RectTransform createRow = ButtonRow(buttons, "CreateRow");
        SetSpacing(createRow, 8f);
        Transform newButton = CreateButton(createRow, "NewButton", "Novo");
        Transform importButton = CreateButton(createRow, "ImportButton", "Importar");
        StyleButton(newButton, AccentNormal, AccentHighlighted, 40, 16, "Novo");
        StyleButton(importButton, ButtonNormal, ButtonHighlighted, 40, 16, "Importar");
        RectTransform editRow = ButtonRow(buttons, "ManageRow");
        SetSpacing(editRow, 8f);
        SetPreferredHeight(editRow, 36);
        Transform duplicateButton = CreateButton(editRow, "DuplicateButton", "Duplicar");
        Transform exportButton = CreateButton(editRow, "ExportButton", "Exportar");
        Transform deleteButton = CreateButton(editRow, "DeleteButton", "Apagar");
        StyleButton(duplicateButton, ButtonNormal, ButtonHighlighted, 36, 14, "Duplicar");
        StyleButton(exportButton, ButtonNormal, ButtonHighlighted, 36, 14, "Exportar");
        StyleButton(deleteButton, DamageNormal, DamageHighlighted, 36, 14, "Apagar");
        MoveTo(place, buttons, 0);
        MoveTo(createRow, buttons, 1);
        MoveTo(editRow, buttons, 2);

        RectTransform templateQuestion = SheetColumn(window, "TemplateQuestion", 6f);
        Transform templateText = CreateText(templateQuestion, "Question", "Começar com qual modelo?", 15, false);
        SheetQuestionButton(templateQuestion, "BlankButton", "Em branco", new UnityAction<int>(panel.CreateFrom), (int)SheetTemplate.Blank);
        SheetQuestionButton(templateQuestion, "DndButton", "D&D", new UnityAction<int>(panel.CreateFrom), (int)SheetTemplate.Dnd);
        SheetQuestionButton(templateQuestion, "CthulhuButton", "Chamado de Cthulhu", new UnityAction<int>(panel.CreateFrom), (int)SheetTemplate.Cthulhu);
        Transform templateBack = CreateButton(templateQuestion, "BackButton", "Voltar");
        StyleButton(templateBack, ButtonNormal, ButtonHighlighted, 36, 15, "Voltar");
        MoveTo(templateText, templateQuestion, 0);

        RectTransform importQuestion = SheetColumn(window, "ImportQuestion", 6f);
        TMP_Text importText = ChatText(importQuestion, "Question", "\"Thorin\" já está na sua lista.", 15, true);
        Transform replaceButton = CreateButton(importQuestion, "ReplaceButton", "Trocar pela do arquivo");
        Transform keepButton = CreateButton(importQuestion, "KeepButton", "Ficar com as duas");
        Transform importBack = CreateButton(importQuestion, "BackButton", "Cancelar");
        StyleButton(replaceButton, AccentNormal, AccentHighlighted, 36, 15, "Trocar pela do arquivo");
        StyleButton(keepButton, AccentNormal, AccentHighlighted, 36, 15, "Ficar com as duas");
        StyleButton(importBack, ButtonNormal, ButtonHighlighted, 36, 15, "Cancelar");
        MoveTo(importText.transform, importQuestion, 0);

        Transform[] order = { title, tabs, list, buttons, templateQuestion, importQuestion };
        for (int i = 0; i < order.Length; i++) MoveTo(order[i], window, i);

        WireClick(newButton, new UnityAction(panel.AskTemplate));
        WireClick(importButton, new UnityAction(panel.Import));
        WireClick(duplicateButton, new UnityAction(panel.DuplicateSelected));
        WireClick(exportButton, new UnityAction(panel.ExportSelected));
        WireClick(deleteButton, new UnityAction(panel.DeleteSelected));
        WireClick(templateBack, new UnityAction(panel.CancelQuestion));
        WireClick(replaceButton, new UnityAction(panel.ReplaceWithImported));
        WireClick(keepButton, new UnityAction(panel.KeepBoth));
        WireClick(importBack, new UnityAction(panel.CancelQuestion));

        SetReference(panel, "panel", window.gameObject);
        SetReference(panel, "charactersTab", charactersTab.GetComponent<Image>());
        SetReference(panel, "creaturesTab", creaturesTab.GetComponent<Image>());
        SetReference(panel, "itemTemplate", template);
        SetReference(panel, "emptyHint", hint.GetComponent<TMP_Text>());
        SetReference(panel, "buttons", buttons.gameObject);
        SetReference(panel, "duplicateButton", duplicateButton.GetComponent<Button>());
        SetReference(panel, "exportButton", exportButton.GetComponent<Button>());
        SetReference(panel, "deleteButton", deleteButton.GetComponent<Button>());
        SetReference(panel, "deleteConfirm", Confirm(deleteButton, "Confirmar?"));
        SetReference(panel, "templateQuestion", templateQuestion.gameObject);
        SetReference(panel, "importQuestion", importQuestion.gameObject);
        SetReference(panel, "importText", importText);
        return window;
    }

    static RectTransform SheetPlaceGroup(Transform buttons, SheetListPanel panel)
    {
        RectTransform group = SheetColumn(buttons, "PlaceGroup", 8f);
        RectTransform row = FindOrCreateChild(group, "PlaceRow", typeof(HorizontalLayoutGroup));
        StyleSheetRow(row, 6f);
        Transform placeButton = CreateButton(row, "PlaceButton", "Colocar na mesa");
        StyleButton(placeButton, AccentNormal, AccentHighlighted, 40, 16, "Colocar na mesa");
        TakeRemainingWidth(placeButton);
        RectTransform count = FindOrCreateChild(row, "Count", typeof(HorizontalLayoutGroup));
        StyleSheetRow(count, 4f);
        Transform fewer = SheetStepButton(count, "FewerButton", "-");
        TMP_Text countText = CenteredText(count, "CountText", "1", 17, true, TextColor);
        FixedWidth(countText.transform, 26f);
        Transform more = SheetStepButton(count, "MoreButton", "+");
        MoveTo(placeButton, row, 0);
        MoveTo(count, row, 1);
        MoveTo(fewer, count, 0);
        MoveTo(countText.transform, count, 1);
        MoveTo(more, count, 2);

        Transform hiddenButton = CreateButton(group, "HiddenButton", "Chegar escondido: Não");
        StyleButton(hiddenButton, Color.white, new Color(0.85f, 0.85f, 0.85f, 1f), 34, 15, "Chegar escondido: Não");
        var hiddenImage = hiddenButton.GetComponent<Image>();
        Undo.RecordObject(hiddenImage, "Chegar escondido");
        hiddenImage.color = ButtonNormal;
        MoveTo(row, group, 0);
        MoveTo(hiddenButton, group, 1);

        WireClick(placeButton, new UnityAction(panel.PlaceSelected));
        WireClick(fewer, new UnityAction(panel.FewerCopies));
        WireClick(more, new UnityAction(panel.MoreCopies));
        WireClick(hiddenButton, new UnityAction(panel.ToggleHidden));

        SetReference(panel, "placeGroup", group.gameObject);
        SetReference(panel, "placeButton", placeButton.GetComponent<Button>());
        SetReference(panel, "placeLabel", placeButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(panel, "countGroup", count.gameObject);
        SetReference(panel, "countText", countText);
        SetReference(panel, "hiddenButton", hiddenButton.gameObject);
        SetReference(panel, "hiddenImage", hiddenImage);
        SetReference(panel, "hiddenLabel", hiddenButton.GetComponentInChildren<TMP_Text>(true));
        return group;
    }

    static RectTransform SheetOffers(Transform parent, SheetSync sync, TokenManager tokens, SheetPanel sheetPanel)
    {
        RectTransform bar = FindOrCreateChild(parent, "OfferBar", typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        StylePrepareBar(bar);
        bar.anchoredPosition = new Vector2(0f, SheetOfferBottom);
        bar.GetComponent<HorizontalLayoutGroup>().spacing = 10f;

        TMP_Text text = ChatText(bar, "OfferText", "Ana quer trazer Thorin", 18, false);
        Transform viewButton = CreateButton(bar, "ViewButton", "Ver ficha");
        Transform refuseButton = CreateButton(bar, "RefuseButton", "Recusar");
        Transform acceptButton = CreateButton(bar, "AcceptButton", "Colocar na mesa");
        StyleButton(viewButton, ButtonNormal, ButtonHighlighted, 40, 16, "Ver ficha");
        StyleButton(refuseButton, ButtonNormal, ButtonHighlighted, 40, 16, "Recusar");
        StyleButton(acceptButton, AccentNormal, AccentHighlighted, 40, 16, "Colocar na mesa");
        FixedWidth(viewButton, 96f);
        FixedWidth(refuseButton, 96f);
        FixedWidth(acceptButton, 150f);
        Transform[] order = { text.transform, viewButton, refuseButton, acceptButton };
        for (int i = 0; i < order.Length; i++) MoveTo(order[i], bar, i);

        var offers = parent.GetComponent<SheetOfferBar>();
        WireClick(viewButton, new UnityAction(offers.OpenSheet));
        WireClick(refuseButton, new UnityAction(offers.Refuse));
        WireClick(acceptButton, new UnityAction(offers.Accept));
        SetReference(offers, "sync", sync);
        SetReference(offers, "tokens", tokens);
        SetReference(offers, "sheetPanel", sheetPanel);
        SetReference(offers, "bar", bar.gameObject);
        SetReference(offers, "text", text);
        SetReference(offers, "acceptLabel", acceptButton.GetComponentInChildren<TMP_Text>(true));
        return bar;
    }

    static void TokenSheetButton(Transform root, TokenInfoPanel panel, SheetPanel sheetPanel, SheetSync sync)
    {
        Transform info = Find(root, "TokenInfoPanel");
        if (info == null) { Warn("TokenInfoPanel"); return; }

        Transform button = CreateButton(info, "SheetButton", "Abrir ficha");
        StyleButton(button, ButtonNormal, ButtonHighlighted, 40, 16, "Abrir ficha");
        Transform damageRow = info.Find("Buttons");
        MoveTo(button, info, damageRow != null ? damageRow.GetSiblingIndex() + 1 : info.childCount - 1);
        WireClick(button, new UnityAction(panel.OpenSheet));
        SetReference(panel, "sync", sync);
        SetReference(panel, "sheetPanel", sheetPanel);
        SetReference(panel, "sheetButton", button.gameObject);
        SetReference(panel, "sheetButtonLabel", button.GetComponentInChildren<TMP_Text>(true));
        RoundCorners(button);
    }

    static RectTransform SheetWindow(Transform parent, SheetPanel panel)
    {
        RectTransform window = SheetBaseWindow(parent, "SheetWindow", 16f + SheetListWidth + SheetGap, SheetWidth);

        RectTransform header = FindOrCreateChild(window, "Header", typeof(HorizontalLayoutGroup));
        StyleSheetRow(header, 12f);
        PortraitImage portrait = Portrait(header, "Portrait", 76f, 32);
        RectTransform texts = SheetColumn(header, "Texts", 4f);
        TakeRemainingWidth(texts);
        TMP_Text nameText = ChatText(texts, "Name", "Thorin", 22, true);
        nameText.fontStyle = FontStyles.Bold;
        nameText.overflowMode = TextOverflowModes.Overflow;
        TMP_Text infoText = ChatText(texts, "Info", "1x1 (Médio), anda 9 m", 14, true);
        infoText.color = ChatSecondary;
        Transform portraitButton = CreateButton(texts, "PortraitButton", "Trocar retrato");
        StyleButton(portraitButton, ButtonNormal, ButtonHighlighted, 36, 15, "Trocar retrato");
        Transform closeButton = CreateButton(header, "CloseButton", "×");
        StyleButton(closeButton, ButtonNormal, ButtonHighlighted, 32, 20, "×");
        FixedWidth(closeButton, 32f);
        MoveTo(portrait.transform, header, 0);
        MoveTo(texts, header, 1);
        MoveTo(closeButton, header, 2);

        RectTransform different = SheetColumn(window, "DifferentGroup", 6f);
        TMP_Text differentText = ChatText(different, "Text", "A sua cópia em Meus é diferente desta, que está na mesa.", 14, true);
        RectTransform differentRow = ButtonRow(different, "Buttons");
        SetPreferredHeight(differentRow, 36);
        Transform useTableButton = CreateButton(differentRow, "UseTableButton", "Usar a da mesa");
        Transform sendMineButton = CreateButton(differentRow, "SendMineButton", "Levar a minha");
        StyleButton(useTableButton, ButtonNormal, ButtonHighlighted, 36, 15, "Usar a da mesa");
        StyleButton(sendMineButton, AccentNormal, AccentHighlighted, 36, 15, "Levar a minha");
        MoveTo(differentText.transform, different, 0);
        MoveTo(differentRow, different, 1);

        SheetView view = BuildSheetView(window);
        SheetEditor editor = BuildSheetEditor(window);

        RectTransform viewRow = ButtonRow(window, "ViewRow");
        Transform editButton = CreateButton(viewRow, "EditButton", "Editar");
        StyleButton(editButton, ButtonNormal, ButtonHighlighted, 44, 18, "Editar");
        Transform modelButton = CreateButton(viewRow, "ModelButton", "Salvar como modelo");
        StyleButton(modelButton, ButtonNormal, ButtonHighlighted, 44, 16, "Salvar como modelo");
        Transform keepButton = CreateButton(viewRow, "KeepButton", "Guardar em Meus");
        StyleButton(keepButton, AccentNormal, AccentHighlighted, 44, 16, "Guardar em Meus");
        MoveTo(editButton, viewRow, 0);
        MoveTo(modelButton, viewRow, 1);
        MoveTo(keepButton, viewRow, 2);

        RectTransform editRow = ButtonRow(window, "EditRow");
        Transform cancelButton = CreateButton(editRow, "CancelButton", "Cancelar");
        Transform saveButton = CreateButton(editRow, "SaveButton", "Salvar ficha");
        StyleButton(cancelButton, ButtonNormal, ButtonHighlighted, 44, 18, "Cancelar");
        StyleButton(saveButton, AccentNormal, AccentHighlighted, 44, 18, "Salvar ficha");

        Transform[] order = { header, different, view.transform, editor.transform, viewRow, editRow };
        for (int i = 0; i < order.Length; i++) MoveTo(order[i], window, i);

        WireClick(portraitButton, new UnityAction(panel.PickPortrait));
        WireClick(closeButton, new UnityAction(panel.Close));
        WireClick(editButton, new UnityAction(panel.Edit));
        WireClick(modelButton, new UnityAction(panel.SaveAsModel));
        WireClick(keepButton, new UnityAction(panel.KeepTableCopy));
        WireClick(useTableButton, new UnityAction(panel.KeepTableCopy));
        WireClick(sendMineButton, new UnityAction(panel.SendMyCopy));
        WireClick(cancelButton, new UnityAction(panel.CancelEdit));
        WireClick(saveButton, new UnityAction(panel.SaveEdit));

        SetReference(panel, "panel", window.gameObject);
        SetReference(panel, "portrait", portrait);
        SetReference(panel, "nameText", nameText);
        SetReference(panel, "infoText", infoText);
        SetReference(panel, "portraitButton", portraitButton.gameObject);
        SetReference(panel, "closeButton", closeButton.gameObject);
        SetReference(panel, "view", view);
        SetReference(panel, "viewRow", viewRow.gameObject);
        SetReference(panel, "modelButton", modelButton.gameObject);
        SetReference(panel, "keepButton", keepButton.gameObject);
        SetReference(panel, "differentGroup", different.gameObject);
        SetReference(panel, "sendMineButton", sendMineButton.GetComponent<Button>());
        SetReference(panel, "useTableConfirm", Confirm(useTableButton, "Confirmar?"));
        SetReference(panel, "editor", editor);
        SetReference(panel, "editRow", editRow.gameObject);
        SetReference(panel, "cancelConfirm", Confirm(cancelButton, "Descartar?"));
        return window;
    }

    static SheetView BuildSheetView(Transform window)
    {
        RectTransform area = SheetArea(window, "View", typeof(SheetView), out RectTransform content);
        var view = area.GetComponent<SheetView>();

        RectTransform resources = SheetColumn(content, "Resources", 10f);
        RectTransform resource = SheetColumn(resources, "ResourceTemplate", 4f);
        RectTransform resourceRow = FindOrCreateChild(resource, "Row", typeof(HorizontalLayoutGroup));
        StyleSheetRow(resourceRow, 6f);
        TMP_Text resourceName = ChatText(resourceRow, "Name", "Vida", 17, false);
        resourceName.overflowMode = TextOverflowModes.Ellipsis;
        TakeRemainingWidth(resourceName.transform);
        Transform minus = SheetStepButton(resourceRow, "MinusButton", "-");
        TMP_InputField value = SheetInput(resourceRow, "ValueField", "0", 6, 32f);
        value.textComponent.alignment = TextAlignmentOptions.Center;
        WidthOverText(value.transform, 62f);
        Transform plus = SheetStepButton(resourceRow, "PlusButton", "+");
        TMP_Text max = ChatText(resourceRow, "Max", "/ 18", 17, false);
        FixedWidth(max.transform, 58f);
        max.color = ChatSecondary;
        Transform[] resourceOrder = { resourceName.transform, minus, value.transform, plus, max.transform };
        for (int i = 0; i < resourceOrder.Length; i++) MoveTo(resourceOrder[i], resourceRow, i);

        RectTransform bar = FindOrCreateChild(resource, "Bar", typeof(Image), typeof(LayoutElement));
        PlainColor(bar, ButtonHighlighted);
        SetPreferredHeight(bar, 8f);
        RectTransform fill = FindOrCreateChild(bar, "Fill", typeof(Image));
        Fill(fill);
        PlainColor(fill, HealNormal);

        var resourceItem = GetOrAddComponent<SheetResourceItem>(resource.gameObject);
        SetReference(resourceItem, "nameText", resourceName);
        SetReference(resourceItem, "valueField", value);
        SetReference(resourceItem, "maxText", max);
        SetReference(resourceItem, "minusButton", minus.GetComponent<Button>());
        SetReference(resourceItem, "plusButton", plus.GetComponent<Button>());
        SetReference(resourceItem, "bar", bar.gameObject);
        SetReference(resourceItem, "fill", fill.GetComponent<Image>());
        Deactivate(resource.gameObject);

        Transform attributesTitle = CreateText(content, "AttributesTitle", "Atributos", 16, true);
        RectTransform attributes = SheetGrid(content, "Attributes", 121f, 62f);
        RectTransform attribute = SheetColumn(attributes, "AttributeTemplate", 0f);
        var attributeImage = GetOrAddComponent<Image>(attribute.gameObject);
        TintImage(attribute, ButtonNormal, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));
        attributeImage.raycastTarget = false;
        var attributeLayout = attribute.GetComponent<VerticalLayoutGroup>();
        attributeLayout.padding = new RectOffset(6, 6, 4, 4);
        attributeLayout.childAlignment = TextAnchor.MiddleCenter;
        TMP_Text attributeValue = ChatText(attribute, "Value", "16", 20, false);
        attributeValue.fontStyle = FontStyles.Bold;
        TMP_Text attributeName = ChatText(attribute, "Name", "Força", 13, true);
        attributeName.color = ChatSecondary;
        attributeValue.alignment = TextAlignmentOptions.Center;
        attributeValue.overflowMode = TextOverflowModes.Truncate;
        attributeName.alignment = TextAlignmentOptions.Center;
        attributeName.overflowMode = TextOverflowModes.Ellipsis;
        MoveTo(attributeValue.transform, attribute, 0);
        MoveTo(attributeName.transform, attribute, 1);
        var attributeItem = GetOrAddComponent<SheetAttributeItem>(attribute.gameObject);
        SetReference(attributeItem, "valueText", attributeValue);
        SetReference(attributeItem, "nameText", attributeName);
        Deactivate(attribute.gameObject);

        Transform rollsTitle = CreateText(content, "RollsTitle", "Rolagens", 16, true);
        RectTransform rolls = SheetGrid(content, "Rolls", 185f, 50f);
        Transform roll = CreateButton(rolls, "RollTemplate", "Ataque");
        StyleButton(roll, ButtonNormal, ButtonHighlighted, 50, 15, "Ataque");
        TMP_Text rollName = ChatText(roll, "Text", "Ataque", 15, false);
        PlaceInHalf(rollName, 0.48f, 1f);
        TMP_Text rollFormula = ChatText(roll, "Formula", "1d20+5", 13, false);
        rollFormula.color = ChatSecondary;
        PlaceInHalf(rollFormula, 0f, 0.5f);
        var rollItem = GetOrAddComponent<SheetRollItem>(roll.gameObject);
        SetReference(rollItem, "button", roll.GetComponent<Button>());
        SetReference(rollItem, "nameText", rollName);
        SetReference(rollItem, "formulaText", rollFormula);
        Deactivate(roll.gameObject);

        RectTransform sections = SheetColumn(content, "Sections", 12f);
        RectTransform section = SheetColumn(sections, "SectionTemplate", 4f);
        TMP_Text sectionTitle = ChatText(section, "Title", "Equipamento", 16, true);
        sectionTitle.fontStyle = FontStyles.Bold;
        TMP_Text sectionBody = ChatText(section, "Body", "Machado, escudo e corda.", 15, true);
        MoveTo(sectionTitle.transform, section, 0);
        MoveTo(sectionBody.transform, section, 1);
        var sectionItem = GetOrAddComponent<SheetSectionItem>(section.gameObject);
        SetReference(sectionItem, "titleText", sectionTitle);
        SetReference(sectionItem, "bodyText", sectionBody);
        Deactivate(section.gameObject);

        Transform[] order = { resources, attributesTitle, attributes, rollsTitle, rolls, sections };
        for (int i = 0; i < order.Length; i++) MoveTo(order[i], content, i);

        SetReference(view, "content", content);
        SetReference(view, "resourceTemplate", resourceItem);
        SetReference(view, "attributeTemplate", attributeItem);
        SetReference(view, "rollTemplate", rollItem);
        SetReference(view, "sectionTemplate", sectionItem);
        SetReference(view, "attributesTitle", attributesTitle.gameObject);
        SetReference(view, "attributesGrid", attributes.gameObject);
        SetReference(view, "rollsTitle", rollsTitle.gameObject);
        SetReference(view, "rollsGrid", rolls.gameObject);
        return view;
    }

    static SheetEditor BuildSheetEditor(Transform window)
    {
        RectTransform area = SheetArea(window, "Editor", typeof(SheetEditor), out RectTransform content);
        var editor = area.GetComponent<SheetEditor>();

        RectTransform nameRow = SheetLabelRow(content, "NameRow", "Nome");
        TMP_InputField nameField = SheetInput(nameRow, "NameField", "Nome", SheetRules.MaxNameLength, 38f);
        RectTransform adventureRow = SheetLabelRow(content, "AdventureRow", "Campanha");
        TMP_InputField adventureField = SheetInput(adventureRow, "AdventureField", "Opcional", SheetRules.MaxNameLength, 38f);
        RectTransform kindRow = SheetLabelRow(content, "KindRow", "Tipo");
        Transform kindButton = SheetChoice(kindRow, "KindButton", "Personagem", new UnityAction(editor.NextKind));
        RectTransform statusRow = SheetLabelRow(content, "StatusRow", "Situação");
        Transform statusButton = SheetChoice(statusRow, "StatusButton", "Ativo", new UnityAction(editor.NextStatus));
        RectTransform sizeRow = SheetLabelRow(content, "SizeRow", "Tamanho");
        Transform sizeButton = SheetChoice(sizeRow, "SizeButton", "1x1 (Médio)", new UnityAction(editor.NextSize));
        RectTransform speedRow = SheetLabelRow(content, "SpeedRow", "Anda (m)");
        TMP_InputField speedField = SheetInput(speedRow, "SpeedField", "9", 6, 38f);
        RectTransform hpRow = SheetLabelRow(content, "HpRow", "Vida");
        TMP_InputField hpField = SheetInput(hpRow, "HpField", "Atual", 5, 38f);
        TMP_Text of = ChatText(hpRow, "Of", "de", 15, false);
        TMP_InputField maxHpField = SheetInput(hpRow, "MaxHpField", "Máximo", 5, 38f);
        MoveTo(of.transform, hpRow, 2);
        MoveTo(maxHpField.transform, hpRow, 3);

        SheetFieldRow resource = SheetRowTemplate(content, "Resources", "Recursos", "+ Recurso", new UnityAction(editor.AddResource),
            out Transform resources, out Button addResource, new SheetColumnField("Nome", SheetRules.MaxLabelLength, 0f),
            new SheetColumnField("Atual", 5, 72f), new SheetColumnField("Máx.", 5, 72f));
        SheetFieldRow attribute = SheetRowTemplate(content, "Attributes", "Atributos", "+ Atributo", new UnityAction(editor.AddAttribute),
            out Transform attributes, out Button addAttribute, new SheetColumnField("Nome", SheetRules.MaxLabelLength, 0f),
            new SheetColumnField("Valor", SheetRules.MaxLabelLength, 110f));
        SheetFieldRow roll = SheetRowTemplate(content, "Rolls", "Rolagens", "+ Rolagem", new UnityAction(editor.AddRoll),
            out Transform rolls, out Button addRoll, new SheetColumnField("Nome", SheetRules.MaxLabelLength, 0f),
            new SheetColumnField("1d20+5", SheetRules.MaxFormulaLength, 130f));
        SheetFieldRow section = SheetRowTemplate(content, "Sections", "Textos", "+ Texto", new UnityAction(editor.AddSection),
            out Transform sections, out Button addSection, new SheetColumnField("Título", SheetRules.MaxLabelLength, 0f));
        AddSectionBody(section);

        Transform[] order = { nameRow, adventureRow, kindRow, statusRow, sizeRow, speedRow, hpRow, resources, attributes, rolls, sections };
        for (int i = 0; i < order.Length; i++) MoveTo(order[i], content, i);

        SetReference(editor, "content", content);
        SetReference(editor, "nameField", nameField);
        SetReference(editor, "adventureField", adventureField);
        SetReference(editor, "speedField", speedField);
        SetReference(editor, "hpField", hpField);
        SetReference(editor, "maxHpField", maxHpField);
        SetReference(editor, "kindRow", kindRow.gameObject);
        SetReference(editor, "kindLabel", kindButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(editor, "sizeRow", sizeRow.gameObject);
        SetReference(editor, "sizeLabel", sizeButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(editor, "speedRow", speedRow.gameObject);
        SetReference(editor, "statusRow", statusRow.gameObject);
        SetReference(editor, "statusLabel", statusButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(editor, "resourceTemplate", resource);
        SetReference(editor, "attributeTemplate", attribute);
        SetReference(editor, "rollTemplate", roll);
        SetReference(editor, "sectionTemplate", section);
        SetReference(editor, "addResourceButton", addResource);
        SetReference(editor, "addAttributeButton", addAttribute);
        SetReference(editor, "addRollButton", addRoll);
        SetReference(editor, "addSectionButton", addSection);
        return editor;
    }

    readonly struct SheetColumnField
    {
        public readonly string Hint;
        public readonly int Limit;
        public readonly float Width;

        public SheetColumnField(string hint, int limit, float width)
        {
            Hint = hint;
            Limit = limit;
            Width = width;
        }
    }

    static SheetFieldRow SheetRowTemplate(Transform content, string name, string title, string addLabel, UnityAction add,
        out Transform group, out Button addButton, params SheetColumnField[] columns)
    {
        RectTransform column = SheetColumn(content, name, 6f);
        group = column;
        Transform heading = CreateText(column, "Title", title, 16, true);
        RectTransform list = SheetColumn(column, "List", 6f);
        RectTransform item = SheetColumn(list, "RowTemplate", 6f);
        RectTransform row = FindOrCreateChild(item, "Row", typeof(HorizontalLayoutGroup));
        StyleSheetRow(row, 6f);

        var fields = new Object[columns.Length];
        for (int i = 0; i < columns.Length; i++)
        {
            TMP_InputField field = SheetInput(row, "Field" + i, columns[i].Hint, columns[i].Limit, 36f);
            if (columns[i].Width > 0f) WidthOverText(field.transform, columns[i].Width);
            MoveTo(field.transform, row, i);
            fields[i] = field;
        }

        Transform remove = CreateButton(row, "RemoveButton", "×");
        StyleButton(remove, ButtonNormal, DamageHighlighted, 36, 18, "×");
        FixedWidth(remove, 32f);
        MoveTo(remove, row, columns.Length);

        var fieldRow = GetOrAddComponent<SheetFieldRow>(item.gameObject);
        SetReferences(fieldRow, "fields", fields);
        SetReference(fieldRow, "removeButton", remove.GetComponent<Button>());
        Deactivate(item.gameObject);

        Transform addTransform = CreateButton(column, "AddButton", addLabel);
        StyleButton(addTransform, ButtonNormal, ButtonHighlighted, 34, 15, addLabel);
        WireClick(addTransform, add);
        addButton = addTransform.GetComponent<Button>();

        MoveTo(heading, column, 0);
        MoveTo(list, column, 1);
        MoveTo(addTransform, column, 2);
        return fieldRow;
    }

    static void AddSectionBody(SheetFieldRow section)
    {
        TMP_InputField title = section.transform.Find("Row/Field0").GetComponent<TMP_InputField>();
        TMP_InputField body = SheetInput(section.transform, "Body", "Escreva aqui", SheetRules.MaxSectionLength, 96f);
        Undo.RecordObject(body, "Texto da ficha");
        body.lineType = TMP_InputField.LineType.MultiLineNewline;
        body.onFocusSelectAll = false;
        body.SetGlobalPointSize(15f);
        var element = body.GetComponent<LayoutElement>();
        Undo.RecordObject(element, "Texto da ficha");
        element.layoutPriority = 1;
        foreach (TMP_Text text in new[] { body.textComponent, (TMP_Text)body.placeholder })
        {
            Undo.RecordObject(text, "Texto da ficha");
            text.alignment = TextAlignmentOptions.TopLeft;
        }
        SetReference(GetOrAddComponent<GrowingTextField>(body.gameObject), "field", body);
        SetReferences(section, "fields", title, body);
    }

    static RectTransform SheetBaseWindow(Transform parent, string name, float left, float width)
    {
        RectTransform window = FindOrCreateChild(parent, name, typeof(Image), typeof(VerticalLayoutGroup));
        GetOrAddComponent<Canvas>(window.gameObject);
        GetOrAddComponent<GraphicRaycaster>(window.gameObject);
        TintImage(window, WindowColor, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"));
        PlaceInCorner(window, new Vector2(0f, 1f), new Vector2(left, BelowToolbar), width);
        window.sizeDelta = new Vector2(width, SheetHeight);
        var layout = window.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(layout, "Janela de personagens");
        layout.padding = new RectOffset(14, 14, 14, 14);
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return window;
    }

    static void SetupSheetWindow(Transform root, Canvas canvas, string name, string key, Vector2 minSize)
    {
        var windows = new List<PanelWindow>();
        AddWindow(root, canvas, name, key, true, windows);
        foreach (PanelWindow added in windows)
        {
            var serialized = new SerializedObject(added);
            serialized.FindProperty("resizeHeight").boolValue = true;
            serialized.FindProperty("minSize").vector2Value = minSize;
            serialized.ApplyModifiedProperties();
            AddToLayoutReset(added);
        }
    }

    static RectTransform SheetArea(Transform window, string name, System.Type script, out RectTransform content)
    {
        RectTransform area = SheetColumn(window, name, 0f);
        GetOrAddComponent(area.gameObject, script);
        var element = GetOrAddComponent<LayoutElement>(area.gameObject);
        Undo.RecordObject(element, "Área da ficha");
        element.flexibleHeight = 1f;

        RectTransform list = TableList(area, out content);
        NarrowScrollbar(list);
        var size = list.GetComponent<LayoutElement>();
        Undo.RecordObject(size, "Área da ficha");
        size.minHeight = 100f;
        var background = list.GetComponent<Image>();
        Undo.RecordObject(background, "Área da ficha");
        background.color = Color.clear;

        var layout = content.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(layout, "Área da ficha");
        layout.padding = new RectOffset(0, 6, 4, 4);
        layout.spacing = 10f;
        return area;
    }

    static RectTransform SheetColumn(Transform parent, string name, float spacing)
    {
        RectTransform column = FindOrCreateChild(parent, name, typeof(VerticalLayoutGroup));
        var layout = column.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(layout, "Coluna da ficha");
        layout.spacing = spacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return column;
    }

    static RectTransform SheetGrid(Transform parent, string name, float width, float height)
    {
        RectTransform grid = FindOrCreateChild(parent, name, typeof(GridLayoutGroup));
        var layout = grid.GetComponent<GridLayoutGroup>();
        Undo.RecordObject(layout, "Grade da ficha");
        layout.cellSize = new Vector2(width, height);
        layout.spacing = new Vector2(6f, 6f);
        return grid;
    }

    static void StyleSheetRow(RectTransform row, float spacing)
    {
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Linha da ficha");
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
    }

    static RectTransform SheetLabelRow(Transform content, string name, string label)
    {
        RectTransform row = FindOrCreateChild(content, name, typeof(HorizontalLayoutGroup));
        StyleSheetRow(row, 8f);
        Transform text = CreateText(row, "Label", label, 15, false);
        FixedWidth(text, SheetLabelWidth);
        MoveTo(text, row, 0);
        return row;
    }

    static TMP_InputField SheetInput(Transform parent, string name, string hint, int limit, float height)
    {
        Transform field = CreateInput(parent, name);
        StyleDarkInput(field, hint);
        SetPreferredHeight(field, height);
        TakeRemainingWidth(field);
        var input = field.GetComponent<TMP_InputField>();
        Undo.RecordObject(input, "Campo da ficha");
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = limit;
        input.richText = false;
        input.restoreOriginalTextOnEscape = false;
        input.SetGlobalPointSize(16f);
        foreach (TMP_Text text in new[] { input.textComponent, (TMP_Text)input.placeholder })
        {
            Undo.RecordObject(text, "Campo da ficha");
            text.alignment = TextAlignmentOptions.Left;
        }
        return input;
    }

    static Transform SheetChoice(Transform row, string name, string label, UnityAction action)
    {
        Transform button = CreateButton(row, name, label);
        StyleButton(button, ButtonNormal, ButtonHighlighted, 38, 16, label);
        TakeRemainingWidth(button);
        WireClick(button, action);
        return button;
    }

    static Transform SheetStepButton(Transform row, string name, string label)
    {
        Transform button = CreateButton(row, name, label);
        StyleButton(button, ButtonNormal, ButtonHighlighted, 32, 20, label);
        FixedWidth(button, 32f);
        return button;
    }

    static Transform SheetTab(Transform tabs, string name, string label, SheetListPanel panel, SheetKind kind)
    {
        Transform tab = CreateButton(tabs, name, label);
        StyleButton(tab, Color.white, new Color(0.85f, 0.85f, 0.85f, 1f), 36, 15, label);
        var image = tab.GetComponent<Image>();
        Undo.RecordObject(image, "Aba");
        image.color = kind == SheetKind.Character ? AccentNormal : ButtonNormal;
        WireIntClick(tab, new UnityAction<int>(panel.ShowKind), (int)kind);
        return tab;
    }

    static void SheetQuestionButton(Transform parent, string name, string label, UnityAction<int> action, int value)
    {
        Transform button = CreateButton(parent, name, label);
        StyleButton(button, AccentNormal, AccentHighlighted, 36, 15, label);
        WireIntClick(button, action, value);
    }

    static ConfirmButton Confirm(Transform button, string question)
    {
        var confirm = GetOrAddComponent<ConfirmButton>(button.gameObject);
        SetReference(confirm, "label", button.GetComponentInChildren<TMP_Text>(true));
        var serialized = new SerializedObject(confirm);
        serialized.FindProperty("question").stringValue = question;
        serialized.ApplyModifiedProperties();
        return confirm;
    }

    static SheetListItem SheetItemTemplate(RectTransform content)
    {
        RectTransform item = FindOrCreateChild(content, "ItemTemplate",
            typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(SheetListItem));
        TintImage(item, ButtonNormal, AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));
        var background = item.GetComponent<Image>();
        var button = item.GetComponent<Button>();
        Undo.RecordObject(button, "Item da lista");
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.normalColor = colors.selectedColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        button.colors = colors;

        var row = item.GetComponent<HorizontalLayoutGroup>();
        StyleSheetRow(item, 10f);
        row.padding = new RectOffset(6, 8, 6, 6);

        PortraitImage portrait = Portrait(item, "Portrait", 40f, 20);
        RectTransform texts = SheetColumn(item, "Texts", 1f);
        TakeRemainingWidth(texts);
        TMP_Text nameText = ChatText(texts, "Name", "Thorin", 16, false);
        nameText.overflowMode = TextOverflowModes.Ellipsis;
        TMP_Text infoText = ChatText(texts, "Info", "Vida 12/18", 13, false);
        infoText.overflowMode = TextOverflowModes.Ellipsis;
        infoText.color = ChatSecondary;
        MoveTo(portrait.transform, item, 0);
        MoveTo(texts, item, 1);

        var listItem = item.GetComponent<SheetListItem>();
        SetReference(listItem, "button", button);
        SetReference(listItem, "background", background);
        SetReference(listItem, "portrait", portrait);
        SetReference(listItem, "nameText", nameText);
        SetReference(listItem, "infoText", infoText);
        Deactivate(item.gameObject);
        return listItem;
    }

    static Transform SheetHint(Transform list)
    {
        TMP_Text hint = ChatText(list, "EmptyHint", "Nenhum personagem ainda.", 15, true);
        hint.color = PlaceholderColor;
        hint.alignment = TextAlignmentOptions.TopLeft;
        RectTransform rect = hint.rectTransform;
        Fill(rect);
        rect.offsetMin = new Vector2(14f, 12f);
        rect.offsetMax = new Vector2(-14f, -12f);
        return hint.transform;
    }

    static PortraitImage Portrait(Transform parent, string name, float size, float initialSize)
    {
        RectTransform portrait = FindOrCreateChild(parent, name, typeof(Image), typeof(LayoutElement), typeof(PortraitImage));
        PlainColor(portrait, ButtonHighlighted);
        var element = portrait.GetComponent<LayoutElement>();
        Undo.RecordObject(element, "Retrato");
        element.minWidth = element.preferredWidth = size;
        element.minHeight = element.preferredHeight = size;

        TMP_Text initial = CenteredText(portrait, "Initial", "T", initialSize, true, TextColor);
        Fill(initial.rectTransform);
        RectTransform picture = FindOrCreateChild(portrait, "Picture", typeof(RawImage));
        Fill(picture);
        var image = picture.GetComponent<RawImage>();
        Undo.RecordObject(image, "Retrato");
        image.raycastTarget = false;
        image.enabled = false;
        MoveTo(initial.transform, portrait, 0);
        MoveTo(picture, portrait, 1);

        var script = portrait.GetComponent<PortraitImage>();
        SetReference(script, "image", image);
        SetReference(script, "placeholder", portrait.GetComponent<Image>());
        SetReference(script, "initialText", initial);
        return script;
    }

    static void PlaceInHalf(TMP_Text text, float bottom, float top)
    {
        RectTransform rect = text.rectTransform;
        Fill(rect);
        rect.anchorMin = new Vector2(0f, bottom);
        rect.anchorMax = new Vector2(1f, top);
        rect.offsetMin = new Vector2(8f, 0f);
        rect.offsetMax = new Vector2(-8f, 0f);
        text.alignment = TextAlignmentOptions.Center;
        text.overflowMode = TextOverflowModes.Ellipsis;
    }

    static void SetSpacing(Transform row, float spacing)
    {
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Espaço da linha");
        layout.spacing = spacing;
    }

    static Component GetOrAddComponent(GameObject target, System.Type type)
    {
        Component component = target.GetComponent(type);
        return component != null ? component : Undo.AddComponent(target, type);
    }

    static void DrawPersonIcon()
    {
        DrawIcon("id-card", new[]
        {
            new[]
            {
                new Vector2(4f, 5f), new Vector2(20f, 5f), new Vector2(21.5f, 6.5f), new Vector2(21.5f, 17.5f), new Vector2(20f, 19f),
                new Vector2(4f, 19f), new Vector2(2.5f, 17.5f), new Vector2(2.5f, 6.5f), new Vector2(4f, 5f)
            },
            Arc(new Vector2(8.5f, 10f), 2f, 0f, 360f),
            Arc(new Vector2(8.5f, 16.5f), 3f, 180f, 360f),
            new[] { new Vector2(14.5f, 10f), new Vector2(18f, 10f) },
            new[] { new Vector2(14.5f, 14f), new Vector2(18f, 14f) }
        });
    }

    static Vector2[] Arc(Vector2 center, float radius, float from, float to)
    {
        const int Steps = 24;
        var points = new Vector2[Steps + 1];
        for (int i = 0; i <= Steps; i++)
        {
            float angle = Mathf.Lerp(from, to, (float)i / Steps) * Mathf.Deg2Rad;
            points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        return points;
    }
}
