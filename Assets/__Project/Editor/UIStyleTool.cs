using TMPro;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using NUnit.Framework.Interfaces;

public static partial class UIStyleTool
{
    static readonly Color PanelColor = new Color32(30, 30, 36, 220);
    static readonly Color ButtonNormal = new Color32(46, 46, 54, 255);
    static readonly Color ButtonHighlighted = new Color32(62, 62, 72, 255);
    static readonly Color TextColor = new Color32(236, 236, 240, 255);
    static readonly Color DamageNormal = new Color32(150, 50, 50, 255);
    static readonly Color DamageHighlighted = new Color32(175, 65, 65, 255);
    static readonly Color HealNormal = new Color32(40, 120, 75, 255);
    static readonly Color HealHighlighted = new Color32(50, 145, 90, 255);
    static readonly Color AccentNormal = new Color32(52, 104, 190, 255);
    static readonly Color AccentHighlighted = new Color32(66, 124, 215, 255);
    static readonly Color InputColor = new Color32(20, 20, 26, 255);
    static readonly Color PlaceholderColor = new Color32(140, 140, 150, 255);
    static readonly Color BackdropColor = new Color32(0, 0, 0, 150);
    static readonly Color WindowColor = new Color32(30, 30, 36, 245);
    const string RoundedSpritePath = "Assets/__Project/Art/UI/RoundedRect.png";
    const int RoundedSize = 64;
    const int RoundedRadius = 16;
    const float PanelRadius = 14f;
    const float ControlRadius = 8f;

    [MenuItem("Tools/Mesa Virtual/Aplicar estilo da interface")]
    static void Apply()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null)
        {
            Debug.LogError("UIStyleTool: objeto 'Canvas' não encontrado na cena.");
            return;
        }

        Undo.SetCurrentGroupName("Aplicar estilo da interface");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        StretchToCanvas(Find(root, "TableSettings"));
        Transform settings = Find(root, "TableSettingsPanel");
        if (settings != null)
        {
            StylePanel(settings);
            PlaceInCorner(settings as RectTransform, new Vector2(0f, 1f), new Vector2(16f, BelowToolbar), 280f);
            StyleButton(Find(settings, "ModeButton"), ButtonNormal, ButtonHighlighted, 48, 20, null);
            StyleButton(Find(settings, "GridButton"), ButtonNormal, ButtonHighlighted, 48, 20, null);
            StyleText(Find(settings, "PixelsLabel"), 18, false);
            StyleText(Find(settings, "OffsetLabel"), 18, false);
            ApplyCalibrationRows(root, settings);
        }
        else Warn("TableSettingsPanel");

        StretchToCanvas(Find(root, "TokenInfo"));
        Transform info = Find(root, "TokenInfoPanel");
        if (info != null)
        {
            StylePanel(info);
            PlaceInCorner(info as RectTransform, new Vector2(1f, 1f), new Vector2(-16f, -16f), 300f);
            StyleText(Find(info, "NameText"), 26, true);
            StyleText(Find(info, "HpText"), 22, false);
            StyleInput(Find(info, "AmountInput"), "Valor");
            SetPreferredHeight(Find(info, "Buttons"), 48);
            StyleButton(Find(info, "Damage"), DamageNormal, DamageHighlighted, 48, 22, "Dano");
            StyleButton(Find(info, "Heal"), HealNormal, HealHighlighted, 48, 22, "Cura");
        }
        else Warn("TokenInfoPanel");

        ApplyCreatePanel(root);
        RoundCorners(root);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: estilo aplicado. Ctrl+Z desfaz tudo de uma vez.");
    }

    [MenuItem("Tools/Mesa Virtual/Aplicar cantos arredondados")]
    static void ApplyRoundedCorners()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null)
        {
            Debug.LogError("UIStyleTool: object 'Canvas' não encontrou na cena.");
            return;
        }

        Undo.SetCurrentGroupName("Aplicar cantos arredondados");
        int group = Undo.GetCurrentGroup();
        int count = RoundCorners(canvasObject.transform);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log($"UIStyleTool: {count} imagens com cantos arredondados.");
    }

    static int RoundCorners(Transform root)
    {
        Sprite rounded = RoundedSprite();
        Sprite background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        Sprite inputSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");
        
        int count = 0;
        foreach(Image image in root.GetComponentsInChildren<Image>(true))
        {
            bool isHandle = image.GetComponent<PanelResizeHandle>() != null;
            bool knowSprite = image.sprite == background || image.sprite == uiSprite || image.sprite == inputSprite || image.sprite == rounded;
            if (!knowSprite && !isHandle) continue;
            if (image.GetComponentInParent<Slider>(true) != null) continue;

            bool control = isHandle || image.GetComponent<Selectable>() != null;
            Undo.RecordObject(image, "Cantos arredondados");
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = RoundedRadius / (control ? ControlRadius : PanelRadius);
            count++;
        }
        return count;
    }

    static Sprite RoundedSprite()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
        if (existing != null) return existing;

        if (!AssetDatabase.IsValidFolder("Assets/__Project/Art/UI"))
            AssetDatabase.CreateFolder("Assets/__Project/Art", "UI");
        
        var texture = new Texture2D(RoundedSize, RoundedSize, TextureFormat.RGBA32, false);
        var pixels = new Color32[RoundedSize * RoundedSize];
        for (int y = 0; y < RoundedSize; y++)
            for (int x = 0; x < RoundedSize; x++)
            {
                byte alpha = (byte)Mathf.RoundToInt(CornerAlpha(x, y) * 255f);
                pixels[y * RoundedSize + x] = new Color32(255, 255, 255, alpha);
            }
        texture.SetPixels32(pixels);
        texture.Apply();
        System.IO.File.WriteAllBytes(RoundedSpritePath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(RoundedSpritePath);

        var importer = (TextureImporter)AssetImporter.GetAtPath(RoundedSpritePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = new Vector4(RoundedRadius, RoundedRadius, RoundedRadius, RoundedRadius);
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(RoundedSpritePath);
    }

    static float CornerAlpha(int x, int y)
    {
        var pixel = new Vector2(x + 0.5f, y + 0.5f);
        var nearest = new Vector2(
            Mathf.Clamp(pixel.x, RoundedRadius, RoundedSize - RoundedRadius),
            Mathf.Clamp(pixel.y, RoundedRadius, RoundedSize - RoundedRadius));
        float distance = Vector2.Distance(pixel, nearest);
        return Mathf.Clamp01(RoundedRadius - distance + 0.5f);
    }

    static void ApplyCreatePanel(Transform root)
    {
        Transform panel = Find(root, "TokenCreatePanel");
        if (panel == null) { Warn("TokenCreatePanel"); return; }

        StretchToCanvas(panel);
        var backdrop = panel.GetComponent<Image>();
        if (backdrop != null)
        {
            Undo.RecordObject(backdrop, "Fundo do painel");
            backdrop.sprite = null;
            backdrop.color = BackdropColor;
            backdrop.raycastTarget = true;
        }
        var oldLayout = panel.GetComponent<VerticalLayoutGroup>();
        if (oldLayout != null) Undo.DestroyObjectImmediate(oldLayout);
        var oldFitter = panel.GetComponent<ContentSizeFitter>();
        if (oldFitter != null) Undo.DestroyObjectImmediate(oldFitter);

        RectTransform window = FindOrCreateChild(panel, "Window", typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        Undo.RecordObject(window, "Janela");
        window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
        window.anchoredPosition = Vector2.zero;
        window.localScale = Vector3.one;
        window.sizeDelta = new Vector2(420f, window.sizeDelta.y);

        var windowImage = window.GetComponent<Image>();
        Undo.RecordObject(windowImage, "Janela");
        windowImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        windowImage.type = Image.Type.Sliced;
        windowImage.color = WindowColor;

        var windowLayout = window.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(windowLayout, "Janela");
        windowLayout.padding = new RectOffset(24, 24, 22, 24);
        windowLayout.spacing = 8f;
        windowLayout.childAlignment = TextAnchor.UpperLeft;
        windowLayout.childControlWidth = true;
        windowLayout.childControlHeight = true;
        windowLayout.childForceExpandWidth = true;
        windowLayout.childForceExpandHeight = false;

        var fitter = window.GetComponent<ContentSizeFitter>();
        Undo.RecordObject(fitter, "Janela");
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Transform title = CreateText(window, "Title", "Novo token", 28, true);
        SetPreferredHeight(title, 40);

        Transform nameLabel = CreateText(window, "NameLabel", "Nome", 18, false);
        Transform nameField = Find(panel, "Nome do Token");
        Transform sizeLabel = CreateText(window, "SizeLabel", "Tamanho", 18, false);
        Transform sizeField = Find(panel, "Dropdown");
        Transform hpLabel = CreateText(window, "HpLabel", "Pontos de vida", 18, false);
        Transform hpField = Find(panel, "Pontos de Vida");
        Transform imageLabel = CreateText(window, "ImageLabel", "Imagem", 18, false);

        RectTransform imageRow = FindOrCreateChild(window, "ImageRow", typeof(HorizontalLayoutGroup));
        var rowLayout = imageRow.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(rowLayout, "Linha da imagem");
        rowLayout.spacing = 12f;
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;
        SetPreferredHeight(imageRow, 96);

        RectTransform frame = FindOrCreateChild(imageRow, "PreviewFrame", typeof(Image), typeof(LayoutElement));
        var frameImage = frame.GetComponent<Image>();
        Undo.RecordObject(frameImage, "Moldura");
        frameImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        frameImage.type = Image.Type.Sliced;
        frameImage.color = InputColor;
        var frameElement = frame.GetComponent<LayoutElement>();
        Undo.RecordObject(frameElement, "Moldura");
        frameElement.minWidth = frameElement.preferredWidth = 96f;
        frameElement.minHeight = frameElement.preferredHeight = 96f;
        frameElement.flexibleWidth = 0f;

        Transform preview = Find(panel, "Previa da Imagem");
        if (preview != null)
        {
            Undo.SetTransformParent(preview, frame, "Prévia");
            var previewRect = preview as RectTransform;
            Undo.RecordObject(previewRect, "Prévia");
            previewRect.anchorMin = Vector2.zero;
            previewRect.anchorMax = Vector2.one;
            previewRect.pivot = new Vector2(0.5f, 0.5f);
            previewRect.offsetMin = new Vector2(4f, 4f);
            previewRect.offsetMax = new Vector2(-4f, -4f);
            previewRect.localScale = Vector3.one;
            var previewElement = preview.GetComponent<LayoutElement>();
            if (previewElement != null) Undo.DestroyObjectImmediate(previewElement);
        }
        else Warn("Previa da Imagem");

        RectTransform imageInfo = FindOrCreateChild(imageRow, "ImageInfo", typeof(VerticalLayoutGroup), typeof(LayoutElement));
        var infoLayout = imageInfo.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(infoLayout, "Informações da imagem");
        infoLayout.spacing = 6f;
        infoLayout.childAlignment = TextAnchor.MiddleLeft;
        infoLayout.childControlWidth = true;
        infoLayout.childControlHeight = true;
        infoLayout.childForceExpandWidth = true;
        infoLayout.childForceExpandHeight = false;
        var infoElement = imageInfo.GetComponent<LayoutElement>();
        Undo.RecordObject(infoElement, "Informações da imagem");
        infoElement.flexibleWidth = 1f;

        Transform chooseButton = Find(panel, "Escolher Imagem");
        Transform fileName = Find(panel, "Nome do Arquivo");
        MoveTo(chooseButton, imageInfo, 0);
        MoveTo(fileName, imageInfo, 1);
        StyleButton(chooseButton, ButtonNormal, ButtonHighlighted, 44, 20, "Escolher imagem");
        StyleText(fileName, 16, false);
        if (fileName != null)
        {
            var fileText = fileName.GetComponent<TMP_Text>();
            Undo.RecordObject(fileText, "Nome do arquivo");
            fileText.color = PlaceholderColor;
            fileText.textWrappingMode = TextWrappingModes.NoWrap;
            fileText.overflowMode = TextOverflowModes.Ellipsis;
            fileText.alignment = TextAlignmentOptions.Left;
            SetPreferredHeight(fileName, 24);
        }

        RectTransform buttonsRow = FindOrCreateChild(window, "ButtonsRow", typeof(HorizontalLayoutGroup));
        var buttonsLayout = buttonsRow.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(buttonsLayout, "Botões");
        buttonsLayout.spacing = 10f;
        buttonsLayout.padding = new RectOffset(0, 0, 10, 0);
        buttonsLayout.childControlWidth = true;
        buttonsLayout.childControlHeight = true;
        buttonsLayout.childForceExpandWidth = true;
        buttonsLayout.childForceExpandHeight = false;
        SetPreferredHeight(buttonsRow, 58);

        Transform cancel = Find(panel, "Cancelar");
        Transform create = Find(panel, "Criar");
        MoveTo(cancel, buttonsRow, 0);
        MoveTo(create, buttonsRow, 1);
        StyleButton(cancel, ButtonNormal, ButtonHighlighted, 48, 22, "Cancelar");
        StyleButton(create, AccentNormal, AccentHighlighted, 48, 22, "Criar");

        Transform[] order = { title, nameLabel, nameField, sizeLabel, sizeField, hpLabel, hpField, imageLabel, imageRow, buttonsRow };
        for (int i = 0; i < order.Length; i++) MoveTo(order[i], window, i);

        StyleDarkInput(nameField, "Nome do token");
        StyleDarkInput(hpField, "10");
        StyleDarkDropdown(sizeField);
        StyleDarkInput(Find(root, "AmountInput"), "Valor");
    }

    [MenuItem("Tools/Mesa Virtual/Montar lista de jogadores")]
    static void SetupPlayers()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        var session = Object.FindAnyObjectByType<SessionService>();
        var sessionPanel = Object.FindAnyObjectByType<SessionPanel>(FindObjectsInactive.Include);
        var tableSync = Object.FindAnyObjectByType<TableSync>(FindObjectsInactive.Include);
        if (canvasObject == null || session == null || sessionPanel == null || tableSync == null)
        {
            Debug.LogError("UIStyleTool: Canvas, SessionService, SessionPanel ou TableSync não encontrado na cena.");
            return;
        }

        Undo.SetCurrentGroupName("Montar lista de jogadores");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        var roster = tableSync.GetComponent<PlayerRoster>();
        if (roster == null) roster = Undo.AddComponent<PlayerRoster>(tableSync.gameObject);
        SetReference(roster, "session", session);

        RectTransform toolbar = FindOrCreateToolbar(root);
        RectTransform spacer = FindOrCreateChild(toolbar, "Spacer", typeof(LayoutElement));
        var spacerElement = spacer.GetComponent<LayoutElement>();
        Undo.RecordObject(spacerElement, "Espaço");
        spacerElement.flexibleHeight = 1f;
        Transform leave = CreateButton(toolbar, "LeaveRoom", "Sair da sala");
        StyleButton(leave, DamageNormal, DamageHighlighted, 48, 20, "Sair da sala");
        var leaveElement = leave.GetComponent<LayoutElement>();
        Undo.RecordObject(leaveElement, "Botão sair");
        leaveElement.flexibleWidth = 0f;
        MoveTo(spacer, toolbar, toolbar.childCount - 1);
        MoveTo(leave, toolbar, toolbar.childCount - 1);

        var leaveClick = leave.GetComponent<Button>();
        Undo.RecordObject(leaveClick, "Ação do botão");
        while (leaveClick.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(leaveClick.onClick, 0);
        UnityEventTools.AddPersistentListener(leaveClick.onClick, new UnityAction(sessionPanel.LeaveRoom));
        SetReference(sessionPanel, "leaveButton", leaveClick);

        RectTransform listPanel = FindOrCreateChild(root, "PlayersList", typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        PlaceInCorner(listPanel, new Vector2(1f, 0f), new Vector2(-16f, 16f), 240f);
        var listImage = listPanel.GetComponent<Image>();
        Undo.RecordObject(listImage, "Lista de jogadores");
        listImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        listImage.type = Image.Type.Sliced;
        listImage.raycastTarget = false;
        var listLayout = listPanel.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(listLayout, "Lista de jogadores");
        listLayout.childControlWidth = true;
        listLayout.childControlHeight = true;
        listLayout.childForceExpandWidth = true;
        listLayout.childForceExpandHeight = false;
        StylePanel(listPanel);
        var listFitter = listPanel.GetComponent<ContentSizeFitter>();
        Undo.RecordObject(listFitter, "Lista de jogadores");
        listFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        listFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Transform listText = CreateText(listPanel, "ListText", "Na mesa (1)", 18, false);
        var listTmp = listText.GetComponent<TMP_Text>();
        Undo.RecordObject(listTmp, "Lista de jogadores");
        listTmp.textWrappingMode = TextWrappingModes.NoWrap;
        listTmp.overflowMode = TextOverflowModes.Ellipsis;
        listTmp.alignment = TextAlignmentOptions.TopLeft;

        Transform notice = CreateText(root, "PlayerNotice", "", 22, true);
        var noticeRect = (RectTransform)notice;
        Undo.RecordObject(noticeRect, "Aviso");
        noticeRect.anchorMin = noticeRect.anchorMax = noticeRect.pivot = new Vector2(0.5f, 1f);
        noticeRect.anchoredPosition = new Vector2(0f, -16f);
        noticeRect.sizeDelta = new Vector2(600f, 40f);
        noticeRect.localScale = Vector3.one;
        var noticeTmp = notice.GetComponent<TMP_Text>();
        Undo.RecordObject(noticeTmp, "Aviso");
        noticeTmp.alignment = TextAlignmentOptions.Center;
        noticeTmp.outlineWidth = 0.2f;
        noticeTmp.outlineColor = new Color32(0, 0, 0, 255);

        GameObject controller = GameObject.Find("PlayersController");
        if (controller == null)
        {
            controller = new GameObject("PlayersController");
            Undo.RegisterCreatedObjectUndo(controller, "Criar PlayersController");
        }
        var playersPanel = controller.GetComponent<PlayersPanel>();
        if (playersPanel == null) playersPanel = Undo.AddComponent<PlayersPanel>(controller);
        SetReference(playersPanel, "session", session);
        SetReference(playersPanel, "roster", roster);
        SetReference(playersPanel, "listPanel", listPanel.gameObject);
        SetReference(playersPanel, "listText", listTmp);
        SetReference(playersPanel, "noticeText", noticeTmp);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: lista de jogadores montada. Ctrl+Z desfaz tudo de uma vez.");
    }

    [MenuItem("Tools/Mesa Virtual/Montar botão de cancelar reconexão")]
    static void SetupReconnectCancel()
    {
        var sessionPanel = Object.FindAnyObjectByType<SessionPanel>(FindObjectsInactive.Include);
        var window = sessionPanel != null
            ? new SerializedObject(sessionPanel).FindProperty("window").objectReferenceValue as GameObject
            : null;
        Transform row = window != null ? Find(window.transform, "ButtonsRow") : null;
        if (sessionPanel == null || row == null)
        {
            Debug.LogError("UIStyleTool: SessionPanel ou a linha de botões da janela de sala não encontrados.");
            return;
        }

        Undo.SetCurrentGroupName("Montar botão de cancelar reconexão");
        int group = Undo.GetCurrentGroup();

        Transform cancel = CreateButton(row, "CancelarReconexao", "Cancelar");
        StyleButton(cancel, ButtonNormal, ButtonHighlighted, 48, 22, "Cancelar");
        MoveTo(cancel, row, row.childCount - 1);

        var click = cancel.GetComponent<Button>();
        Undo.RecordObject(click, "Ação do botão");
        while (click.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(click.onClick, 0);
        UnityEventTools.AddPersistentListener(click.onClick, new UnityAction(sessionPanel.CancelReconnect));
        SetReference(sessionPanel, "cancelButton", click);

        Undo.RecordObject(cancel.gameObject, "Esconder botão");
        cancel.gameObject.SetActive(false);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(sessionPanel.gameObject.scene);
        Debug.Log("UIStyleTool: botão de cancelar reconexão montado.");
    }

    [MenuItem("Tools/Mesa Virtual/Montar versão e relatório")]
    static void SetupVersionReport()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        var session = Object.FindAnyObjectByType<SessionService>();
        var sessionPanel = Object.FindAnyObjectByType<SessionPanel>(FindObjectsInactive.Include);
        var roster = Object.FindAnyObjectByType<PlayerRoster>(FindObjectsInactive.Include);
        var window = sessionPanel != null
            ? new SerializedObject(sessionPanel).FindProperty("window").objectReferenceValue as GameObject
            : null;
        Transform row = window != null ? Find(window.transform, "ButtonsRow") : null;
        if (canvasObject == null || session == null || roster == null || row == null)
        {
            Debug.LogError("UIStyleTool: Canvas, SessionService, PlayerRoster ou a janela de sala não encontrados.");
            return;
        }

        Undo.SetCurrentGroupName("Montar versão e relatório");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;
        Transform sessionWindow = row.parent;

        GameObject controller = GameObject.Find("ReportController");
        if (controller == null)
        {
            controller = new GameObject("ReportController");
            Undo.RegisterCreatedObjectUndo(controller, "Criar ReportController");
        }
        var log = controller.GetComponent<LogRecorder>();
        if (log == null) log = Undo.AddComponent<LogRecorder>(controller);
        var report = controller.GetComponent<ProblemReport>();
        if (report == null) report = Undo.AddComponent<ProblemReport>(controller);

        Transform windowReport = CreateButton(sessionWindow, "RelatorioSala", "Copiar relatório");
        StyleButton(windowReport, ButtonNormal, ButtonHighlighted, 36, 16, "Copiar relatório");
        MoveTo(windowReport, sessionWindow, sessionWindow.childCount - 1);
        WireClick(windowReport, report);

        Transform version = CreateText(sessionWindow, "VersionText", "v0.0.0", 14, false);
        var versionTmp = version.GetComponent<TMP_Text>();
        Undo.RecordObject(versionTmp, "Versão");
        versionTmp.alignment = TextAlignmentOptions.Center;
        versionTmp.color = PlaceholderColor;
        MoveTo(version, sessionWindow, sessionWindow.childCount - 1);
        SetReference(sessionPanel, "versionText", versionTmp);

        RectTransform toolbar = FindOrCreateToolbar(root);
        Transform toolbarReport = CreateButton(toolbar, "RelatorioMesa", "Copiar relatório");
        StyleButton(toolbarReport, ButtonNormal, ButtonHighlighted, 40, 16, "Copiar relatório");
        Transform leave = toolbar.Find("LeaveRoom");
        MoveTo(toolbarReport, toolbar, leave != null ? leave.GetSiblingIndex() : toolbar.childCount - 1);
        WireClick(toolbarReport, report);

        Transform feedback = CreateText(root, "ReportFeedback", "", 20, true);
        var feedbackRect = (RectTransform)feedback;
        Undo.RecordObject(feedbackRect, "Aviso do relatório");
        feedbackRect.anchorMin = feedbackRect.anchorMax = feedbackRect.pivot = new Vector2(0.5f, 1f);
        feedbackRect.anchoredPosition = new Vector2(0f, -60f);
        feedbackRect.sizeDelta = new Vector2(700f, 36f);
        feedbackRect.localScale = Vector3.one;
        var feedbackTmp = feedback.GetComponent<TMP_Text>();
        Undo.RecordObject(feedbackTmp, "Aviso do relatório");
        feedbackTmp.alignment = TextAlignmentOptions.Center;
        feedbackTmp.outlineWidth = 0.2f;
        feedbackTmp.outlineColor = new Color32(0, 0, 0, 255);

        SetReference(report, "log", log);
        SetReference(report, "session", session);
        SetReference(report, "roster", roster);
        SetReference(report, "feedbackText", feedbackTmp);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: versão e relatório montados.");
    }

    [MenuItem("Tools/Mesa Virtual/Montar barra de combate")]
    static void SetupCombatBar()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        var tokens = Object.FindAnyObjectByType<TokenManager>();
        var masterOnly = Object.FindAnyObjectByType<MasterOnlyGroup>(FindObjectsInactive.Include);
        if (canvasObject == null || tokens == null || masterOnly == null)
        {
            Debug.LogError("UIStyleTool: Canvas, TokenManager ou MasterOnlyGroup não encontrados.");
            return;
        }

        Undo.SetCurrentGroupName("Montar barra de combate");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        RectTransform bar = FindOrCreateChild(root, "CombatBar", typeof(HorizontalLayoutGroup), typeof(CombatBar));
        Undo.RecordObject(bar, "Barra de combate");
        bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 1f);
        bar.anchoredPosition = new Vector2(0f, BelowToolbar);
        bar.sizeDelta = new Vector2(780f, 44f);
        bar.localScale = Vector3.one;

        var layout = bar.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Barra de combate");
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;

        Transform status = CreateText(bar, "Status", "Combate · Rodada 1", 22, true);
        var statusTmp = status.GetComponent<TMP_Text>();
        Undo.RecordObject(statusTmp, "Status do combate");
        statusTmp.alignment = TextAlignmentOptions.Center;
        statusTmp.outlineWidth = 0.2f;
        statusTmp.outlineColor = new Color32(0, 0, 0, 255);
        var statusElement = status.GetComponent<LayoutElement>();
        if (statusElement == null) statusElement = Undo.AddComponent<LayoutElement>(status.gameObject);
        Undo.RecordObject(statusElement, "Largura do status");
        statusElement.preferredWidth = 260f;

        Transform toggle = CreateButton(bar, "CombatButton", "Iniciar combate");
        StyleButton(toggle, AccentNormal, AccentHighlighted, 44, 18, "Iniciar combate");
        Transform newRound = CreateButton(bar, "NewRoundButton", "Nova rodada");
        StyleButton(newRound, ButtonNormal, ButtonHighlighted, 44, 18, "Nova rodada");
        Transform undo = CreateButton(bar, "UndoButton", "Desfazer");
        StyleButton(undo, ButtonNormal, ButtonHighlighted, 44, 18, "Desfazer");
        MoveTo(status, bar, 0);
        MoveTo(undo, bar, 1);
        MoveTo(toggle, bar, 2);
        MoveTo(newRound, bar, 3);

        var combatBar = bar.GetComponent<CombatBar>();
        WireClick(toggle, new UnityAction(combatBar.ToggleCombat));
        WireClick(newRound, new UnityAction(combatBar.NewRound));
        WireClick(undo, new UnityAction(combatBar.UndoMove));

        SetReference(combatBar, "tokens", tokens);
        SetReference(combatBar, "statusText", statusTmp);
        SetReference(combatBar, "toggleLabel", toggle.GetComponentInChildren<TMP_Text>(true));
        SetReference(combatBar, "newRoundButton", newRound.GetComponent<Button>());
        SetReference(combatBar, "undoButton", undo.GetComponent<Button>());

        AddMasterOnlyTarget(masterOnly, toggle.gameObject);
        AddMasterOnlyTarget(masterOnly, newRound.gameObject);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: barra de combate montada.");
    }

     [MenuItem("Tools/Mesa Virtual/Montar janelas ajustáveis")]
    static void SetupWindows()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        Canvas canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;
        if (canvas == null)
        {
            Debug.LogError("UIStyleTool: Canvas não encontrado.");
            return;
        }

        Undo.SetCurrentGroupName("Montar janelas ajustáveis");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        var windows = new List<PanelWindow>();
        AddWindow(root, canvas, "TokenInfoPanel", "token-info", true, windows);
        AddWindow(root, canvas, "TableSettingsPanel", "table-settings", true, windows);
        AddWindow(root, canvas, "MusicWindow", "music", true, windows);
        AddWindow(root, canvas, "PlayersList", "players", true, windows);
        AddWindow(root, canvas, "CombatBar", "combat", false, windows);

        RectTransform toolbar = FindOrCreateToolbar(root);
        Transform resetButton = CreateButton(toolbar, "ResetWindowsButton", "Restaurar janelas");
        var reset = resetButton.GetComponent<PanelLayoutReset>();
        if (reset == null) reset = Undo.AddComponent<PanelLayoutReset>(resetButton.gameObject);

        var serializedReset = new SerializedObject(reset);
        SerializedProperty list = serializedReset.FindProperty("windows");
        list.arraySize = windows.Count;
        for (int i = 0; i < windows.Count; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = windows[i];
        serializedReset.ApplyModifiedProperties();
        WireClick(resetButton, new UnityAction(reset.ResetAll));

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log($"UIStyleTool: {windows.Count} janelas ajustáveis montadas.");
    }

    static void AddWindow(Transform root, Canvas canvas, string name, string key, bool resizable, List<PanelWindow> windows)
    {
        Transform target = Find(root, name);
        if (target == null)
        {
            Warn(name);
            return;
        }

        var window = target.GetComponent<PanelWindow>();
        if (window == null) window = Undo.AddComponent<PanelWindow>(target.gameObject);
        var drag = target.GetComponent<PanelDragHandle>();
        if (drag == null) drag = Undo.AddComponent<PanelDragHandle>(target.gameObject);

        SetReference(window, "canvas", canvas);
        SetReference(drag, "window", window);
        var serializedWindow = new SerializedObject(window);
        serializedWindow.FindProperty("layoutKey").stringValue = key;
        serializedWindow.ApplyModifiedProperties();

        var background = target.GetComponent<Image>();
        if (background != null)
        {
            Undo.RecordObject(background, "Fundo arrastável");
            background.raycastTarget = true;
        }

        if (resizable)
        {
            RectTransform handle = FindOrCreateChild(target, "ResizeHandle", typeof(Image), typeof(LayoutElement), typeof(PanelResizeHandle));
            Undo.RecordObject(handle, "Puxador");
            handle.anchorMin = handle.anchorMax = handle.pivot = new Vector2(1f, 0f);
            handle.anchoredPosition = Vector2.zero;
            handle.sizeDelta = new Vector2(24f, 24f);
            handle.localScale = Vector3.one;
            handle.SetAsLastSibling();

            var element = handle.GetComponent<LayoutElement>();
            Undo.RecordObject(element, "Puxador fora do layout");
            element.ignoreLayout = true;

            var handleImage = handle.GetComponent<Image>();
            Undo.RecordObject(handleImage, "Cor do puxador");
            handleImage.color = new Color32(255, 255, 255, 45);

            SetReference(handle.GetComponent<PanelResizeHandle>(), "window", window);
        }

        windows.Add(window);
    }

    const string IconFolder = "Assets/__Project/Art/Icons";
    const float ToolbarButtonSize = 44f;
    const float BelowToolbar = -72f;

    [MenuItem("Tools/Mesa Virtual/Montar barra do topo")]
    static void SetupTopToolbar()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        var players = Object.FindAnyObjectByType<PlayersPanel>(FindObjectsInactive.Include);
        if (canvasObject == null || players == null)
        {
            Debug.LogError("UIStyleTool: Canvas ou PlayersPanel não encontrados.");
            return;
        }

        Undo.SetCurrentGroupName("Montar barra do topo");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        RectTransform toolbar = FindOrCreateToolbar(root);
        RectTransform items = ToolbarItems(toolbar);
        ToolbarTooltip tooltip = CreateToolbarTooltip(root);

        Transform spacer = items.Find("Spacer");
        if (spacer != null) Undo.DestroyObjectImmediate(spacer.gameObject);
        MoveDeleteToTokenInfo(root);

        int index = 0;
        IconButton(items, "LoadMap", "map", "Carregar mapa", null, tooltip, index++);
        IconButton(items, "NewToken", "user-plus", "Novo token", null, tooltip, index++);
        var saves = Object.FindAnyObjectByType<TableSaveService>(FindObjectsInactive.Include);
        if (saves != null)
        {
            ToolbarButton saveButton = IconButton(items, "SaveButton", "save", "Salvar mesa", null, tooltip, index++);
            WireClick(saveButton.transform, new UnityAction(saves.SaveNow));
            ToolbarButton loadButton = IconButton(items, "LoadButton", "folder-open", "Mesas", null, tooltip, index++);
            var tables = Object.FindAnyObjectByType<TablesPanel>(FindObjectsInactive.Include);
            WireClick(loadButton.transform, tables != null ? new UnityAction(tables.Toggle) : new UnityAction(saves.LoadLast));
            AddMasterOnly(toolbar, saveButton.gameObject, loadButton.gameObject);
        }
        IconButton(items, "SettingsButton", "settings", "Configurações da mesa", Window(root, "TableSettingsPanel"), tooltip, index++);
        Divider(items, "Divider1", index++);
        ToolbarButton combat = IconButton(items, "CombatToggle", "swords", "Combate", Window(root, "CombatBar"), tooltip, index++);
        WireClick(combat.transform, new UnityAction(combat.TogglePanel));
        ToolbarButton playersButton = IconButton(items, "PlayersButton", "users", "Jogadores", Window(root, "PlayersList"), tooltip, index++);
        WireClick(playersButton.transform, new UnityAction(players.TogglePanel));
        IconButton(items, "MusicButton", "music", "Música", Window(root, "MusicWindow"), tooltip, index++);
        Divider(items, "Divider2", index++);
        IconButton(items, "RelatorioMesa", "file-text", "Copiar relatório", null, tooltip, index++);
        IconButton(items, "ResetWindowsButton", "rotate-ccw", "Restaurar janelas", null, tooltip, index++);
        IconButton(items, "LeaveRoom", "log-out", "Sair da sala", null, tooltip, index++);
        Divider(items, "Divider3", index++);

        ToolbarButton toggle = IconButton(toolbar, "ToolbarToggle", "chevron-up", "Esconder ou mostrar a barra (H)", null, tooltip, 1);
        var toggleElement = toggle.GetComponent<LayoutElement>();
        Undo.RecordObject(toggleElement, "Largura da setinha");
        toggleElement.preferredWidth = 28f;

        var collapse = toolbar.GetComponent<ToolbarCollapse>();
        if (collapse == null) collapse = Undo.AddComponent<ToolbarCollapse>(toolbar.gameObject);
        SetReference(collapse, "items", items.gameObject);
        SetReference(collapse, "arrow", toggle.transform.Find("Icon").GetComponent<Image>());
        SetReference(collapse, "hideIcon", IconSprite("chevron-up"));
        SetReference(collapse, "showIcon", IconSprite("chevron-down"));
        WireClick(toggle.transform, new UnityAction(collapse.Toggle));

        PlaceTop(Find(root, "CombatBar"), BelowToolbar);
        PlaceTop(Find(root, "MoveNotice"), BelowToolbar - 52f);
        PlaceTop(Find(root, "ReportFeedback"), BelowToolbar - 96f);
        PlaceInCorner(Find(root, "TableSettingsPanel") as RectTransform, new Vector2(0f, 1f), new Vector2(16f, BelowToolbar), 280f);

        RoundCorners(toolbar);
        RoundCorners(tooltip.transform);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: barra do topo montada.");
    }

    [MenuItem("Tools/Mesa Virtual/Montar save da mesa")]
    static void SetupTableSave()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        var tokens = Object.FindAnyObjectByType<TokenManager>(FindObjectsInactive.Include);
        var map = Object.FindAnyObjectByType<MapBoard>(FindObjectsInactive.Include);
        var grid = Object.FindAnyObjectByType<TableGrid>(FindObjectsInactive.Include);
        var images = Object.FindAnyObjectByType<ImageService>(FindObjectsInactive.Include);
        var roster = Object.FindAnyObjectByType<PlayerRoster>(FindObjectsInactive.Include);
        if (canvasObject == null || tokens == null || map == null || grid == null || images == null || roster == null)
        {
            Debug.LogError("UIStyleTool: Canvas, TokenManager, MapBoard, TableGrid, ImageService ou PlayerRoster não encontrados.");
            return;
        }

        Undo.SetCurrentGroupName("Montar save da mesa");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        var saves = Object.FindAnyObjectByType<TableSaveService>(FindObjectsInactive.Include);
        if (saves == null)
        {
            var saveObject = new GameObject("TableSave");
            Undo.RegisterCreatedObjectUndo(saveObject, "Criar TableSave");
            saves = Undo.AddComponent<TableSaveService>(saveObject);
        }
        SetReference(saves, "tokens", tokens);
        SetReference(saves, "map", map);
        SetReference(saves, "grid", grid);
        SetReference(saves, "images", images);
        SetReference(saves, "roster", roster);

        Transform noticeText = CreateText(root, "SaveNoticeText", "Mesa salva.", 18, false);
        var noticeRect = (RectTransform)noticeText;
        Undo.RecordObject(noticeRect, "Aviso do save");
        noticeRect.anchorMin = noticeRect.anchorMax = noticeRect.pivot = new Vector2(0.5f, 1f);
        noticeRect.sizeDelta = new Vector2(600f, 40f);
        noticeRect.anchoredPosition = new Vector2(0f, BelowToolbar - 140f);
        noticeRect.localScale = Vector3.one;
        var noticeLabel = noticeText.GetComponent<TextMeshProUGUI>();
        Undo.RecordObject(noticeLabel, "Aviso do save");
        noticeLabel.alignment = TextAlignmentOptions.Center;
        Activate(noticeText);

        var notice = saves.GetComponent<SaveNotice>();
        if (notice == null) notice = Undo.AddComponent<SaveNotice>(saves.gameObject);
        SetReference(notice, "saves", saves);
        SetReference(notice, "label", noticeLabel);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: save da mesa montado.");

        SetupTopToolbar();
    }

    [MenuItem("Tools/Mesa Virtual/Montar janela de mesas")]
    static void SetupTablesWindow()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        var saves = Object.FindAnyObjectByType<TableSaveService>(FindObjectsInactive.Include);
        if (canvasObject == null || saves == null)
        {
            Debug.LogError("UIStyleTool: Canvas ou TableSaveService não encontrados (rode antes \"Montar save da mesa\").");
            return;
        }

        Undo.SetCurrentGroupName("Montar janela de mesas");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        RectTransform panel = FindOrCreateChild(root, "TablesPanel", typeof(Image), typeof(TablesPanel));
        StretchToCanvas(panel);
        var backdrop = panel.GetComponent<Image>();
        Undo.RecordObject(backdrop, "Fundo das mesas");
        backdrop.sprite = null;
        backdrop.color = BackdropColor;
        backdrop.raycastTarget = true;

        RectTransform window = FindOrCreateChild(panel, "Window", typeof(Image), typeof(VerticalLayoutGroup));
        Undo.RecordObject(window, "Janela de mesas");
        window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
        window.anchoredPosition = Vector2.zero;
        window.sizeDelta = new Vector2(620f, 720f);
        window.localScale = Vector3.one;

        var windowImage = window.GetComponent<Image>();
        Undo.RecordObject(windowImage, "Janela de mesas");
        windowImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        windowImage.type = Image.Type.Sliced;
        windowImage.color = WindowColor;

        var windowLayout = window.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(windowLayout, "Janela de mesas");
        windowLayout.padding = new RectOffset(24, 24, 20, 24);
        windowLayout.spacing = 10f;
        windowLayout.childAlignment = TextAnchor.UpperLeft;
        windowLayout.childControlWidth = true;
        windowLayout.childControlHeight = true;
        windowLayout.childForceExpandWidth = true;
        windowLayout.childForceExpandHeight = false;

        Transform title = CreateText(window, "Title", "Mesas", 28, true);
        SetPreferredHeight(title, 40);
        Transform current = CreateText(window, "CurrentLabel", "Mesa atual", 16, false);
        SetPreferredHeight(current, 24);
        SecondaryText(current, false);

        RectTransform list = TableList(window, out RectTransform content);
        TableListItem template = TableItemTemplate(content);

        Transform empty = CreateText(window, "EmptyLabel", "Nenhuma mesa salva ainda. Salve a mesa atual ou crie uma nova.", 16, false);
        SetPreferredHeight(empty, 24);
        SecondaryText(empty, true);

        Transform nameField = TableNameField(window);

        RectTransform actions = ButtonRow(window, "ActionsRow");
        Transform create = CreateButton(actions, "NewTableButton", "Nova mesa");
        Transform rename = CreateButton(actions, "RenameButton", "Renomear");
        Transform duplicate = CreateButton(actions, "DuplicateButton", "Duplicar");

        RectTransform files = ButtonRow(window, "FileRow");
        Transform importButton = CreateButton(files, "ImportButton", "Importar");
        Transform exportButton = CreateButton(files, "ExportButton", "Exportar");

        RectTransform confirm = FindOrCreateChild(window, "ConfirmRow", typeof(Image), typeof(VerticalLayoutGroup));
        var confirmImage = confirm.GetComponent<Image>();
        Undo.RecordObject(confirmImage, "Confirmação");
        confirmImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        confirmImage.type = Image.Type.Sliced;
        confirmImage.color = InputColor;
        var confirmLayout = confirm.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(confirmLayout, "Confirmação");
        confirmLayout.padding = new RectOffset(12, 12, 10, 12);
        confirmLayout.spacing = 8f;
        confirmLayout.childControlWidth = true;
        confirmLayout.childControlHeight = true;
        confirmLayout.childForceExpandWidth = true;
        confirmLayout.childForceExpandHeight = false;
        Transform confirmText = CreateText(confirm, "ConfirmText", "Tem certeza?", 18, false);
        SetPreferredHeight(confirmText, 48);
        var confirmLabel = confirmText.GetComponent<TMP_Text>();
        Undo.RecordObject(confirmLabel, "Confirmação");
        confirmLabel.textWrappingMode = TextWrappingModes.Normal;
        RectTransform confirmButtons = ButtonRow(confirm, "ConfirmButtons");
        Transform no = CreateButton(confirmButtons, "ConfirmNo", "Cancelar");
        Transform yes = CreateButton(confirmButtons, "ConfirmYes", "Confirmar");

        RectTransform main = ButtonRow(window, "MainRow");
        Transform delete = CreateButton(main, "DeleteButton", "Apagar");
        Transform close = CreateButton(main, "CloseButton", "Fechar");
        Transform open = CreateButton(main, "OpenButton", "Abrir");

        foreach (Transform button in new[] { rename, duplicate, importButton, exportButton, no, close })
            StyleButton(button, ButtonNormal, ButtonHighlighted, 44, 18, null);
        StyleButton(create, AccentNormal, AccentHighlighted, 44, 18, null);
        StyleButton(open, AccentNormal, AccentHighlighted, 44, 18, null);
        StyleButton(yes, DamageNormal, DamageHighlighted, 44, 18, null);
        StyleButton(delete, DamageNormal, DamageHighlighted, 44, 18, null);

        Transform[] order = { title, current, list, empty, nameField, actions, files, confirm, main };
        for (int i = 0; i < order.Length; i++) MoveTo(order[i], window, i);

        var tables = panel.GetComponent<TablesPanel>();
        SetReference(tables, "saves", saves);
        SetReference(tables, "listContent", content);
        SetReference(tables, "itemTemplate", template);
        SetReference(tables, "currentLabel", current.GetComponent<TMP_Text>());
        SetReference(tables, "emptyLabel", empty.GetComponent<TMP_Text>());
        SetReference(tables, "nameField", nameField.GetComponent<TMP_InputField>());
        SetReference(tables, "openButton", open.GetComponent<Button>());
        SetReference(tables, "openLabel", open.GetComponentInChildren<TMP_Text>(true));
        SetReference(tables, "renameButton", rename.GetComponent<Button>());
        SetReference(tables, "duplicateButton", duplicate.GetComponent<Button>());
        SetReference(tables, "deleteButton", delete.GetComponent<Button>());
        SetReference(tables, "exportButton", exportButton.GetComponent<Button>());
        SetReference(tables, "confirmRow", confirm.gameObject);
        SetReference(tables, "confirmText", confirmLabel);

        WireClick(create, new UnityAction(tables.CreateTable));
        WireClick(rename, new UnityAction(tables.RenameSelected));
        WireClick(duplicate, new UnityAction(tables.DuplicateSelected));
        WireClick(delete, new UnityAction(tables.DeleteSelected));
        WireClick(importButton, new UnityAction(tables.ImportTable));
        WireClick(exportButton, new UnityAction(tables.ExportSelected));
        WireClick(close, new UnityAction(tables.Close));
        WireClick(open, new UnityAction(tables.OpenSelected));
        WireClick(no, new UnityAction(tables.HideConfirm));
        WireClick(yes, new UnityAction(tables.Confirm));

        RoundCorners(panel);

        MoveTo(panel, root, root.childCount - 1);
        MoveTo(root.Find("SaveNoticeText"), root, root.childCount - 1);
        Deactivate(confirm.gameObject);
        Deactivate(panel.gameObject);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: janela de mesas montada.");

        SetupTopToolbar();
    }

    static RectTransform TableList(Transform window, out RectTransform content)
    {
        Transform existing = window.Find("TableList");
        GameObject scrollObject;
        if (existing != null) scrollObject = existing.gameObject;
        else
        {
            var resources = new DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
            };
            scrollObject = DefaultControls.CreateScrollView(resources);
            scrollObject.name = "TableList";
            Undo.RegisterCreatedObjectUndo(scrollObject, "Lista de mesas");
            foreach (Transform part in scrollObject.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = window.gameObject.layer;
            scrollObject.transform.SetParent(window, false);
        }

        var scroll = scrollObject.GetComponent<ScrollRect>();
        Undo.RecordObject(scroll, "Lista de mesas");
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 30f;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

        Transform horizontalBar = scrollObject.transform.Find("Scrollbar Horizontal");
        if (horizontalBar != null)
        {
            scroll.horizontalScrollbar = null;
            Undo.DestroyObjectImmediate(horizontalBar.gameObject);
        }

        var background = scrollObject.GetComponent<Image>();
        Undo.RecordObject(background, "Lista de mesas");
        background.color = InputColor;

        var element = scrollObject.GetComponent<LayoutElement>();
        if (element == null) element = Undo.AddComponent<LayoutElement>(scrollObject);
        Undo.RecordObject(element, "Lista de mesas");
        element.minHeight = 240f;
        element.flexibleHeight = 1f;

        RectTransform viewport = scroll.viewport;
        var mask = viewport.GetComponent<Mask>();
        if (mask != null) Undo.DestroyObjectImmediate(mask);
        if (viewport.GetComponent<RectMask2D>() == null) Undo.AddComponent<RectMask2D>(viewport.gameObject);
        var viewportImage = viewport.GetComponent<Image>();
        if (viewportImage != null)
        {
            Undo.RecordObject(viewportImage, "Lista de mesas");
            viewportImage.color = Color.clear;
        }

        content = scroll.content;
        Undo.RecordObject(content, "Lista de mesas");
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        var contentLayout = content.GetComponent<VerticalLayoutGroup>();
        if (contentLayout == null) contentLayout = Undo.AddComponent<VerticalLayoutGroup>(content.gameObject);
        Undo.RecordObject(contentLayout, "Lista de mesas");
        contentLayout.padding = new RectOffset(8, 8, 8, 8);
        contentLayout.spacing = 6f;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        var contentFitter = content.GetComponent<ContentSizeFitter>();
        if (contentFitter == null) contentFitter = Undo.AddComponent<ContentSizeFitter>(content.gameObject);
        Undo.RecordObject(contentFitter, "Lista de mesas");
        contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        return (RectTransform)scrollObject.transform;
    }

    static TableListItem TableItemTemplate(RectTransform content)
    {
        RectTransform item = FindOrCreateChild(content, "ItemTemplate",
            typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(TableListItem));

        var image = item.GetComponent<Image>();
        Undo.RecordObject(image, "Item da lista");
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;
        image.color = ButtonNormal;

        var button = item.GetComponent<Button>();
        Undo.RecordObject(button, "Item da lista");
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.85f, 0.9f, 1f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.75f, 1f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1f;
        button.colors = colors;

        var row = item.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(row, "Item da lista");
        row.padding = new RectOffset(8, 12, 8, 8);
        row.spacing = 12f;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = true;
        row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
        SetPreferredHeight(item, 80);

        RectTransform frame = FindOrCreateChild(item, "ThumbFrame", typeof(LayoutElement));
        var frameElement = frame.GetComponent<LayoutElement>();
        Undo.RecordObject(frameElement, "Miniatura");
        frameElement.minWidth = frameElement.preferredWidth = 100f;
        frameElement.minHeight = frameElement.preferredHeight = 64f;
        frameElement.flexibleWidth = 0f;

        RectTransform thumb = FindOrCreateChild(frame, "Thumbnail", typeof(RawImage), typeof(AspectRatioFitter));
        var thumbImage = thumb.GetComponent<RawImage>();
        Undo.RecordObject(thumbImage, "Miniatura");
        thumbImage.raycastTarget = false;
        var fitter = thumb.GetComponent<AspectRatioFitter>();
        Undo.RecordObject(fitter, "Miniatura");
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 1f;

        RectTransform texts = FindOrCreateChild(item, "Texts", typeof(VerticalLayoutGroup), typeof(LayoutElement));
        var textsLayout = texts.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(textsLayout, "Textos do item");
        textsLayout.spacing = 2f;
        textsLayout.childAlignment = TextAnchor.MiddleLeft;
        textsLayout.childControlWidth = true;
        textsLayout.childControlHeight = true;
        textsLayout.childForceExpandWidth = true;
        textsLayout.childForceExpandHeight = false;
        var textsElement = texts.GetComponent<LayoutElement>();
        Undo.RecordObject(textsElement, "Textos do item");
        textsElement.flexibleWidth = 1f;

        Transform tableName = CreateText(texts, "Name", "Mesa", 20, true);
        var nameLabel = tableName.GetComponent<TMP_Text>();
        Undo.RecordObject(nameLabel, "Nome da mesa");
        nameLabel.overflowMode = TextOverflowModes.Truncate;
        Transform info = CreateText(texts, "Info", "Salva em", 15, false);
        SecondaryText(info, false);

        var listItem = item.GetComponent<TableListItem>();
        SetReference(listItem, "button", button);
        SetReference(listItem, "background", image);
        SetReference(listItem, "thumbnail", thumbImage);
        SetReference(listItem, "thumbnailFitter", fitter);
        SetReference(listItem, "nameText", nameLabel);
        SetReference(listItem, "infoText", info.GetComponent<TMP_Text>());

        Deactivate(item.gameObject);
        return listItem;
    }

    static Transform TableNameField(Transform window)
    {
        Transform field = window.Find("NameField");
        if (field == null)
        {
            var resources = new TMP_DefaultControls.Resources
            {
                inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd")
            };
            GameObject created = TMP_DefaultControls.CreateInputField(resources);
            created.name = "NameField";
            Undo.RegisterCreatedObjectUndo(created, "Nome da mesa");
            foreach (Transform part in created.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = window.gameObject.layer;
            created.transform.SetParent(window, false);
            field = created.transform;
        }

        var input = field.GetComponent<TMP_InputField>();
        Undo.RecordObject(input, "Nome da mesa");
        input.characterLimit = TableLibrary.MaxNameLength;
        input.lineType = TMP_InputField.LineType.SingleLine;
        StyleDarkInput(field, "Nome da mesa");
        return field;
    }

    static RectTransform ButtonRow(Transform parent, string name)
    {
        RectTransform row = FindOrCreateChild(parent, name, typeof(HorizontalLayoutGroup));
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Linha de botões");
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        SetPreferredHeight(row, 44);
        return row;
    }

    static void SecondaryText(Transform target, bool wrap)
    {
        var text = target.GetComponent<TMP_Text>();
        Undo.RecordObject(text, "Texto secundário");
        text.color = PlaceholderColor;
        text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
    }

    static void TruncateBoldTexts(Transform root)
    {
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            bool isBold = (text.fontStyle & FontStyles.Bold) != 0;
            if (!isBold || text.overflowMode != TextOverflowModes.Ellipsis) continue;

            Undo.RecordObject(text, "Texto em negrito");
            text.overflowMode = TextOverflowModes.Truncate;
        }
    }

    static void Deactivate(GameObject target)
    {
        if (!target.activeSelf) return;
        Undo.RecordObject(target, "Esconder");
        target.SetActive(false);
    }

    static void AddMasterOnly(Transform toolbar, params GameObject[] objects)
    {
        var masterOnly = toolbar.GetComponent<MasterOnlyGroup>();
        if (masterOnly == null) { Warn("MasterOnlyGroup"); return; }

        var serialized = new SerializedObject(masterOnly);
        SerializedProperty targets = serialized.FindProperty("targets");
        foreach (GameObject target in objects)
        {
            bool present = false;
            for (int i = 0; i < targets.arraySize; i++)
                if (targets.GetArrayElementAtIndex(i).objectReferenceValue == target) present = true;
            if (present) continue;

            targets.arraySize++;
            targets.GetArrayElementAtIndex(targets.arraySize - 1).objectReferenceValue = target;
        }
        serialized.ApplyModifiedProperties();
    }

    static RectTransform ToolbarItems(RectTransform toolbar)
    {
        RectTransform items = FindOrCreateChild(toolbar, "Items", typeof(HorizontalLayoutGroup));
        for (int i = toolbar.childCount - 1; i >= 0; i--)
        {
            Transform child = toolbar.GetChild(i);
            if (child == items || child.name == "ToolbarToggle") continue;
            MoveTo(child, items, 0);
        }
        MoveTo(items, toolbar, 0);

        var layout = items.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Itens da barra");
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        return items;
    }

    static ToolbarButton IconButton(Transform toolbar, string name, string icon, string label,
        PanelWindow panel, ToolbarTooltip tooltip, int index)
    {
        RectTransform rect = FindOrCreateChild(toolbar, name, typeof(Image), typeof(Button), typeof(LayoutElement), typeof(ToolbarButton));
        MoveTo(rect, toolbar, index);

        foreach (TMP_Text text in rect.GetComponentsInChildren<TMP_Text>(true))
            Undo.DestroyObjectImmediate(text.gameObject);

        var button = rect.GetComponent<Button>();
        Undo.RecordObject(button, "Botão da barra");
        button.targetGraphic = rect.GetComponent<Image>();
        StyleButton(rect, ButtonNormal, ButtonHighlighted, ToolbarButtonSize, 18, null);

        var element = rect.GetComponent<LayoutElement>();
        Undo.RecordObject(element, "Tamanho do botão");
        element.preferredWidth = ToolbarButtonSize;
        element.flexibleWidth = 0f;

        RectTransform iconRect = FindOrCreateChild(rect, "Icon", typeof(Image));
        Undo.RecordObject(iconRect, "Ícone");
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(24f, 24f);
        iconRect.localScale = Vector3.one;

        var iconImage = iconRect.GetComponent<Image>();
        Undo.RecordObject(iconImage, "Ícone");
        iconImage.sprite = IconSprite(icon);
        iconImage.color = TextColor;
        iconImage.raycastTarget = false;
        iconImage.preserveAspect = true;

        var toolbarButton = rect.GetComponent<ToolbarButton>();
        var serialized = new SerializedObject(toolbarButton);
        serialized.FindProperty("label").stringValue = label;
        serialized.FindProperty("panel").objectReferenceValue = panel;
        serialized.FindProperty("tooltip").objectReferenceValue = tooltip;
        serialized.ApplyModifiedProperties();
        return toolbarButton;
    }

    static Sprite IconSprite(string icon)
    {
        string path = $"{IconFolder}/{icon}.png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) { Warn(path); return null; }

        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void Divider(Transform toolbar, string name, int index)
    {
        RectTransform rect = FindOrCreateChild(toolbar, name, typeof(Image), typeof(LayoutElement));
        MoveTo(rect, toolbar, index);

        var image = rect.GetComponent<Image>();
        Undo.RecordObject(image, "Divisória");
        image.color = new Color32(255, 255, 255, 40);
        image.raycastTarget = false;

        var element = rect.GetComponent<LayoutElement>();
        Undo.RecordObject(element, "Divisória");
        element.preferredWidth = 2f;
        element.preferredHeight = 28f;
    }

    static ToolbarTooltip CreateToolbarTooltip(Transform root)
    {
        RectTransform rect = FindOrCreateChild(root, "ToolbarTooltip",
            typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter), typeof(ToolbarTooltip));
        Activate(rect);
        Undo.RecordObject(rect, "Dica da barra");
        rect.SetAsLastSibling();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.localScale = Vector3.one;

        var image = rect.GetComponent<Image>();
        Undo.RecordObject(image, "Dica da barra");
        if (image.sprite == null) image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;
        image.color = WindowColor;
        image.raycastTarget = false;

        var layout = rect.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Dica da barra");
        layout.padding = new RectOffset(10, 10, 6, 6);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var fitter = rect.GetComponent<ContentSizeFitter>();
        Undo.RecordObject(fitter, "Dica da barra");
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Transform label = CreateText(rect, "Label", "Dica", 16, false);
        var tooltip = rect.GetComponent<ToolbarTooltip>();
        SetReference(tooltip, "label", label.GetComponent<TMP_Text>());
        return tooltip;
    }

    static void MoveDeleteToTokenInfo(Transform root)
    {
        Transform delete = Find(root, "DeleteToken");
        Transform info = Find(root, "TokenInfoPanel");
        if (delete == null || info == null) { Warn("DeleteToken / TokenInfoPanel"); return; }

        Transform hide = info.Find("HideButton");
        int index = hide != null ? hide.GetSiblingIndex() + 1 : info.childCount - 1;
        MoveTo(delete, info, index);
        StyleButton(delete, DamageNormal, DamageHighlighted, 44, 18, "Apagar token");
    }

    static PanelWindow Window(Transform root, string name)
    {
        Transform target = Find(root, name);
        PanelWindow window = target != null ? target.GetComponent<PanelWindow>() : null;
        if (window == null) Warn(name + " (PanelWindow)");
        return window;
    }

    static void PlaceTop(Transform target, float y)
    {
        var rect = target as RectTransform;
        if (rect == null) return;
        Undo.RecordObject(rect, "Posição abaixo da barra");
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
    }

    [MenuItem("Tools/Mesa Virtual/Montar painel de música")]
    static void SetupMusic()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        var tableSync = Object.FindAnyObjectByType<TableSync>(FindObjectsInactive.Include);
        var network = Object.FindAnyObjectByType<Unity.Netcode.NetworkManager>(FindObjectsInactive.Include);
        var masterOnly = Object.FindAnyObjectByType<MasterOnlyGroup>(FindObjectsInactive.Include);
        if (canvasObject == null || tableSync == null || network == null || masterOnly == null)
        {
            Debug.LogError("UIStyleTool: Canvas, TableSync, NetworkManager ou MasterOnlyGroup não encontrados.");
            return;
        }

        Undo.SetCurrentGroupName("Montar painel de música");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        MusicLibrary library = FindOrCreateMusicLibrary();

        GameObject playerObject = GameObject.Find("MusicPlayer");
        if (playerObject == null)
        {
            playerObject = new GameObject("MusicPlayer");
            Undo.RegisterCreatedObjectUndo(playerObject, "Criar MusicPlayer");
        }
        AudioSource[] sources = playerObject.GetComponents<AudioSource>();
        AudioSource sourceA = sources.Length > 0 ? sources[0] : Undo.AddComponent<AudioSource>(playerObject);
        AudioSource sourceB = sources.Length > 1 ? sources[1] : Undo.AddComponent<AudioSource>(playerObject);
        SetupMusicSource(sourceA);
        SetupMusicSource(sourceB);
        var player = playerObject.GetComponent<MusicPlayer>();
        if (player == null) player = Undo.AddComponent<MusicPlayer>(playerObject);
        SetReference(player, "sourceA", sourceA);
        SetReference(player, "sourceB", sourceB);

        var sync = tableSync.GetComponent<MusicSync>();
        if (sync == null) sync = Undo.AddComponent<MusicSync>(tableSync.gameObject);
        SetReference(sync, "player", player);
        SetReference(sync, "library", library);
        SetReference(sync, "network", network);

        RectTransform musicRoot = FindOrCreateChild(root, "Music", typeof(MusicPanel));
        StretchToCanvas(musicRoot);
        var musicPanel = musicRoot.GetComponent<MusicPanel>();

        RectTransform window = FindOrCreateChild(musicRoot, "MusicWindow", typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        StylePanel(window);
        PlaceInCorner(window, new Vector2(1f, 0f), new Vector2(-16f, 16f), 300f);
        var windowLayout = window.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(windowLayout, "Painel de música");
        windowLayout.childControlWidth = true;
        windowLayout.childControlHeight = true;
        windowLayout.childForceExpandWidth = true;
        windowLayout.childForceExpandHeight = false;
        var fitter = window.GetComponent<ContentSizeFitter>();
        Undo.RecordObject(fitter, "Painel de música");
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Transform nowPlaying = CreateText(window, "NowPlaying", "Sem música", 18, true);

        RectTransform controls = FindOrCreateChild(window, "MasterControls", typeof(VerticalLayoutGroup));
        var controlsLayout = controls.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(controlsLayout, "Controles do mestre");
        controlsLayout.spacing = 8f;
        controlsLayout.childControlWidth = true;
        controlsLayout.childControlHeight = true;
        controlsLayout.childForceExpandWidth = true;
        controlsLayout.childForceExpandHeight = false;

        RectTransform situations = FindOrCreateChild(controls, "Situations", typeof(GridLayoutGroup));
        var grid = situations.GetComponent<GridLayoutGroup>();
        Undo.RecordObject(grid, "Situações");
        grid.cellSize = new Vector2(128f, 40f);
        grid.spacing = new Vector2(8f, 8f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        for (int i = 0; i < MusicPanel.SituationNames.Length; i++)
        {
            Transform button = CreateButton(situations, "Situation" + i, MusicPanel.SituationNames[i]);
            StyleButton(button, ButtonNormal, ButtonHighlighted, 40, 15, MusicPanel.SituationNames[i]);
            WireIntClick(button, new UnityAction<int>(musicPanel.PlaySituation), i);
        }

        RectTransform row = FindOrCreateChild(controls, "Row", typeof(HorizontalLayoutGroup));
        var rowLayout = row.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(rowLayout, "Linha de controles");
        rowLayout.spacing = 8f;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;
        Transform mode = CreateButton(row, "ModeButton", "Modo: repetir");
        Transform next = CreateButton(row, "NextButton", "Próxima");
        Transform stop = CreateButton(row, "StopButton", "Parar");
        StyleButton(mode, ButtonNormal, ButtonHighlighted, 40, 14, null);
        StyleButton(next, ButtonNormal, ButtonHighlighted, 40, 15, "Próxima");
        StyleButton(stop, DamageNormal, DamageHighlighted, 40, 15, "Parar");
        WireClick(mode, new UnityAction(musicPanel.CycleMode));
        WireClick(next, new UnityAction(musicPanel.Next));
        WireClick(stop, new UnityAction(musicPanel.Stop));

        Transform volumeLabel = CreateText(window, "VolumeLabel", "Volume", 16, false);
        Transform volume = window.Find("Volume");
        if (volume == null)
        {
            GameObject sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
            Undo.RegisterCreatedObjectUndo(sliderObject, "Criar volume");
            sliderObject.name = "Volume";
            foreach (Transform part in sliderObject.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = window.gameObject.layer;
            volume = sliderObject.transform;
            volume.SetParent(window, false);
        }
        SetPreferredHeight(volume, 20);
        StyleSlider(volume);

        MoveTo(nowPlaying, window, 0);
        MoveTo(controls, window, 1);
        MoveTo(volumeLabel, window, 2);
        MoveTo(volume, window, 3);

        RectTransform toolbar = FindOrCreateToolbar(root);
        Transform toggle = CreateButton(toolbar, "MusicButton", "Música");
        StyleButton(toggle, ButtonNormal, ButtonHighlighted, 52, 22, "Música");
        Transform before = toolbar.Find("RelatorioMesa");
        if (before == null) before = toolbar.Find("LeaveRoom");
        int index = toolbar.childCount - 1;
        if (before != null)
        {
            index = before.GetSiblingIndex();
            if (toggle.GetSiblingIndex() < index) index--;
        }
        MoveTo(toggle, toolbar, index);
        WireClick(toggle, new UnityAction(musicPanel.TogglePanel));

        SetReference(musicPanel, "music", sync);
        SetReference(musicPanel, "player", player);
        SetReference(musicPanel, "panel", window.gameObject);
        SetReference(musicPanel, "nowPlayingText", nowPlaying.GetComponent<TMP_Text>());
        SetReference(musicPanel, "modeLabel", mode.GetComponentInChildren<TMP_Text>(true));
        SetReference(musicPanel, "volumeSlider", volume.GetComponent<Slider>());
        AddMasterOnlyTarget(masterOnly, controls.gameObject);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: painel de música montado.");
    }

    const string FogMaterialPath = "Assets/__Project/Art/HighLightMaterial.mat";
    const string AmbienceShaderPath = "Assets/__Project/Art/Shaders/Ambience.shader";
    const string VisionShadeShaderPath = "Assets/__Project/Art/Shaders/VisionShade.shader";
    const string TokenLightShaderPath = "Assets/__Project/Art/Shaders/TokenLight.shader";
    const string ParticleMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";

    [MenuItem("Tools/Mesa Virtual/Montar visão")]
    static void SetupFog()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        Canvas canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;
        var tableSync = Object.FindAnyObjectByType<TableSync>(FindObjectsInactive.Include);
        var map = Object.FindAnyObjectByType<MapBoard>(FindObjectsInactive.Include);
        var tokens = Object.FindAnyObjectByType<TokenManager>(FindObjectsInactive.Include);
        var pointer = Object.FindAnyObjectByType<TablePointer>(FindObjectsInactive.Include);
        var cameraController = Object.FindAnyObjectByType<TableCameraController>(FindObjectsInactive.Include);
        var material = AssetDatabase.LoadAssetAtPath<Material>(FogMaterialPath);
        var ambienceShader = AssetDatabase.LoadAssetAtPath<Shader>(AmbienceShaderPath);
        var particleMaterial = AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath);
        var shadeShader = AssetDatabase.LoadAssetAtPath<Shader>(VisionShadeShaderPath);
        var lightShader = AssetDatabase.LoadAssetAtPath<Shader>(TokenLightShaderPath);
        var roster = Object.FindAnyObjectByType<PlayerRoster>(FindObjectsInactive.Include);
        var session = Object.FindAnyObjectByType<SessionService>(FindObjectsInactive.Include);
        var saves = Object.FindAnyObjectByType<TableSaveService>(FindObjectsInactive.Include);
        var tableGrid = Object.FindAnyObjectByType<TableGrid>(FindObjectsInactive.Include);
        if (canvas == null || tableSync == null || map == null || tokens == null || pointer == null || cameraController == null || material == null || ambienceShader == null || particleMaterial == null)
        {
            Debug.LogError("UIStyleTool: Canvas, TableSync, MapBoard, TokenManager, TablePointer, TableCameraController, HighLightMaterial, Ambience.shader ou ParticlesUnlit não encontrados.");
            return;
        }
        if (shadeShader == null || lightShader == null || roster == null || session == null || saves == null || tableGrid == null)
        {
            Debug.LogError("UIStyleTool: VisionShade.shader, TokenLight.shader, PlayerRoster, SessionService, TableSaveService ou TableGrid não encontrados.");
            return;
        }

        Undo.SetCurrentGroupName("Montar visão");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        GameObject fogObject = GameObject.Find("MapFog");
        if (fogObject == null)
        {
            fogObject = new GameObject("MapFog");
            Undo.RegisterCreatedObjectUndo(fogObject, "Criar MapFog");
        }
        var fog = GetOrAddComponent<MapFog>(fogObject);
        var brush = GetOrAddComponent<FogBrush>(fogObject);
        var overlay = GetOrAddComponent<FogPaintOverlay>(fogObject);
        var ambience = GetOrAddComponent<TableAmbience>(fogObject);
        var particles = GetOrAddComponent<AmbienceParticles>(fogObject);
        SetReference(fog, "map", map);
        SetReference(brush, "fog", fog);
        SetReference(brush, "pointer", pointer);
        SetReference(brush, "tokens", tokens);
        SetReference(brush, "grid", tableGrid);
        SetReference(brush, "cameraController", cameraController);
        SetReference(brush, "cam", cameraController.GetComponent<Camera>());
        SetReference(brush, "cursorTemplate", material);
        SetReference(overlay, "fog", fog);
        SetReference(overlay, "map", map);
        SetReference(overlay, "brush", brush);
        SetReference(overlay, "template", material);
        SetReference(ambience, "fog", fog);
        SetReference(ambience, "map", map);
        SetReference(ambience, "shader", ambienceShader);
        SetReference(particles, "ambience", ambience);
        SetReference(particles, "cam", cameraController.GetComponent<Camera>());
        SetReference(particles, "material", particleMaterial);

        var visibility = GetOrAddComponent<TokenVisibility>(fogObject);
        var shade = GetOrAddComponent<VisionShade>(fogObject);
        var lights = GetOrAddComponent<TokenLights>(fogObject);
        SetReference(visibility, "tokens", tokens);
        SetReference(visibility, "fog", fog);
        SetReference(visibility, "map", map);
        SetReference(visibility, "roster", roster);
        SetReference(visibility, "network", ReferenceOf(tokens, "network"));
        SetReference(shade, "fog", fog);
        SetReference(shade, "map", map);
        SetReference(shade, "tokens", tokens);
        SetReference(shade, "session", session);
        SetReference(shade, "ambience", ambience);
        SetReference(shade, "shader", shadeShader);
        SetReference(lights, "tokens", tokens);
        SetReference(lights, "fog", fog);
        SetReference(lights, "map", map);
        SetReference(lights, "ambience", ambience);
        SetReference(lights, "shader", lightShader);
        SetReference(tokens, "visibility", visibility);
        SetReference(saves, "fog", fog);

        RectTransform vignetteRect = FindOrCreateChild(root, "NightVignette", typeof(Image), typeof(AmbienceVignette));
        StretchToCanvas(vignetteRect);
        MoveTo(vignetteRect, root, 0);
        var vignetteImage = vignetteRect.GetComponent<Image>();
        Undo.RecordObject(vignetteImage, "Borda da noite");
        vignetteImage.raycastTarget = false;
        var vignette = vignetteRect.GetComponent<AmbienceVignette>();
        SetReference(vignette, "ambience", ambience);
        SetReference(vignette, "image", vignetteImage);

        var sync = GetOrAddComponent<FogSync>(tableSync.gameObject);
        SetReference(sync, "fog", fog);

        RectTransform fogRoot = FindOrCreateChild(root, "Fog", typeof(FogPanel));
        StretchToCanvas(fogRoot);
        var panel = fogRoot.GetComponent<FogPanel>();

        RectTransform window = FindOrCreateChild(fogRoot, "FogWindow", typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        RenameChild(window, "DefaultButton", "TimeButton");
        StylePanel(window);
        PlaceInCorner(window, new Vector2(0f, 0f), new Vector2(16f, 16f), 280f);
        var windowLayout = window.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(windowLayout, "Janela da névoa");
        windowLayout.childControlWidth = true;
        windowLayout.childControlHeight = true;
        windowLayout.childForceExpandWidth = true;
        windowLayout.childForceExpandHeight = false;
        var fitter = window.GetComponent<ContentSizeFitter>();
        Undo.RecordObject(fitter, "Janela da névoa");
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Transform title = CreateText(window, "Title", "Visão", 20, true);
        Transform timeButton = CreateButton(window, "TimeButton", "Hora: Dia");

        RectTransform toolRow = ButtonRow(window, "ToolRow");
        var toolLayout = toolRow.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(toolLayout, "Linha das formas");
        toolLayout.spacing = 6f;
        Image toolRectangle = ShapeButton(toolRow, "ToolRectangle", "square", 0);
        Image toolCircle = ShapeButton(toolRow, "ToolCircle", "circle", 1);
        Image toolPolygon = ShapeButton(toolRow, "ToolPolygon", "pentagon", 2);
        Image toolLine = ShapeButton(toolRow, "ToolLine", "waypoints", 3);
        Image toolFree = ShapeButton(toolRow, "ToolFree", "brush", 4);

        RectTransform modeRow = ButtonRow(window, "ModeRow");
        Transform oldPaint = window.Find("PaintButton");
        if (oldPaint != null) MoveTo(oldPaint, modeRow, 0);
        Transform paintButton = CreateButton(modeRow, "PaintButton", "Parede");
        Transform fillButton = CreateButton(modeRow, "FillButton", "Cheio");
        MoveTo(paintButton, modeRow, 0);
        MoveTo(fillButton, modeRow, 1);

        Transform snapButton = CreateButton(window, "SnapButton", "Encaixar na grade: Sim");

        RectTransform sizeRow = FindOrCreateChild(window, "SizeRow", typeof(HorizontalLayoutGroup));
        var rowLayout = sizeRow.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(rowLayout, "Linha do tamanho");
        rowLayout.spacing = 6f;
        rowLayout.childAlignment = TextAnchor.MiddleCenter;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = true;
        SetPreferredHeight(sizeRow, 40);
        Transform smaller = CreateButton(sizeRow, "SizeDown", "-");
        Transform sizeLabel = CreateText(sizeRow, "SizeLabel", "Tamanho: 6 m", 18, false);
        Transform bigger = CreateButton(sizeRow, "SizeUp", "+");
        var sizeText = sizeLabel.GetComponent<TMP_Text>();
        Undo.RecordObject(sizeText, "Tamanho");
        sizeText.alignment = TextAlignmentOptions.Center;
        FixedWidth(smaller, 44f);
        FixedWidth(bigger, 44f);
        var labelElement = sizeLabel.GetComponent<LayoutElement>();
        if (labelElement == null) labelElement = Undo.AddComponent<LayoutElement>(sizeLabel.gameObject);
        Undo.RecordObject(labelElement, "Tamanho");
        labelElement.flexibleWidth = 1f;
        MoveTo(smaller, sizeRow, 0);
        MoveTo(sizeLabel, sizeRow, 1);
        MoveTo(bigger, sizeRow, 2);

        RectTransform actionRow = ButtonRow(window, "ActionRow");
        Transform finishButton = CreateButton(actionRow, "FinishButton", "Concluir");
        StyleButton(finishButton, AccentNormal, AccentHighlighted, 40, 18, "Concluir");
        Transform undoButton = CreateButton(actionRow, "UndoButton", "Desfazer");
        MoveTo(finishButton, actionRow, 0);
        MoveTo(undoButton, actionRow, 1);

        Transform clearButton = CreateButton(window, "ClearButton", "Limpar paredes");
        StyleButton(clearButton, DamageNormal, DamageHighlighted, 40, 18, "Limpar paredes");
        Transform hint = CreateText(window, "Hint", "Retângulo: arraste de um canto ao outro. Câmera: botão do meio ou dois dedos.", 14, false);
        SecondaryText(hint, true);

        MoveTo(title, window, 0);
        MoveTo(timeButton, window, 1);
        MoveTo(toolRow, window, 2);
        MoveTo(modeRow, window, 3);
        MoveTo(snapButton, window, 4);
        MoveTo(sizeRow, window, 5);
        MoveTo(actionRow, window, 6);
        MoveTo(clearButton, window, 7);
        MoveTo(hint, window, 8);

        WireClick(timeButton, new UnityAction(panel.ToggleTime));
        WireIntClick(toolRectangle.transform, new UnityAction<int>(panel.SetTool), (int)WallTool.Rectangle);
        WireIntClick(toolCircle.transform, new UnityAction<int>(panel.SetTool), (int)WallTool.Circle);
        WireIntClick(toolPolygon.transform, new UnityAction<int>(panel.SetTool), (int)WallTool.Polygon);
        WireIntClick(toolLine.transform, new UnityAction<int>(panel.SetTool), (int)WallTool.Line);
        WireIntClick(toolFree.transform, new UnityAction<int>(panel.SetTool), (int)WallTool.Free);
        WireClick(paintButton, new UnityAction(panel.TogglePaint));
        WireClick(fillButton, new UnityAction(panel.ToggleFill));
        WireClick(snapButton, new UnityAction(panel.ToggleSnap));
        WireFloatClick(smaller, new UnityAction<float>(panel.ChangeSize), -1f);
        WireFloatClick(bigger, new UnityAction<float>(panel.ChangeSize), 1f);
        WireClick(finishButton, new UnityAction(panel.FinishShape));
        WireClick(undoButton, new UnityAction(panel.UndoPaint));
        WireClick(clearButton, new UnityAction(panel.ClearPaint));

        SetReference(panel, "tokens", tokens);
        SetReference(panel, "fog", fog);
        SetReference(panel, "brush", brush);
        SetReference(panel, "panel", window.gameObject);
        SetReference(panel, "timeLabel", timeButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(panel, "paintLabel", paintButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(panel, "sizeLabel", sizeText);
        SetReference(panel, "clearLabel", clearButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(panel, "fillLabel", fillButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(panel, "snapLabel", snapButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(panel, "hintLabel", hint.GetComponent<TMP_Text>());
        SetReference(panel, "fillButton", fillButton.gameObject);
        SetReference(panel, "sizeRow", sizeRow.gameObject);
        SetReference(panel, "finishButton", finishButton.gameObject);
        SetReferences(panel, "toolButtons", toolFree, toolRectangle, toolCircle, toolPolygon, toolLine);

        var windows = new List<PanelWindow>();
        AddWindow(root, canvas, "FogWindow", "fog", false, windows);
        foreach (PanelWindow added in windows)
            AddToLayoutReset(added);

        RectTransform toolbar = FindOrCreateToolbar(root);
        RectTransform items = ToolbarItems(toolbar);
        var tooltip = Object.FindAnyObjectByType<ToolbarTooltip>(FindObjectsInactive.Include);
        Transform settingsButton = items.Find("SettingsButton");
        int index = settingsButton != null ? settingsButton.GetSiblingIndex() + 1 : items.childCount;
        ToolbarButton fogButton = IconButton(items, "FogButton", "eye", "Visão e hora", Window(root, "FogWindow"), tooltip, index);
        WireClick(fogButton.transform, new UnityAction(panel.TogglePanel));
        AddMasterOnly(toolbar, fogButton.gameObject);

        RoundCorners(window);
        BuildTokenVision(root, fog);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: visão montada.");
    }

    static Image ShapeButton(Transform row, string name, string icon, int index)
    {
        RectTransform rect = FindOrCreateChild(row, name, typeof(Image), typeof(Button), typeof(LayoutElement));
        MoveTo(rect, row, index);

        var button = rect.GetComponent<Button>();
        Undo.RecordObject(button, "Botão de forma");
        button.targetGraphic = rect.GetComponent<Image>();
        StyleButton(rect, Color.white, new Color(0.85f, 0.85f, 0.85f, 1f), 44, 18, null);

        var image = rect.GetComponent<Image>();
        Undo.RecordObject(image, "Botão de forma");
        image.color = ButtonNormal;

        var element = rect.GetComponent<LayoutElement>();
        Undo.RecordObject(element, "Botão de forma");
        element.flexibleWidth = 1f;

        RectTransform iconRect = FindOrCreateChild(rect, "Icon", typeof(Image));
        Undo.RecordObject(iconRect, "Ícone");
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(24f, 24f);
        iconRect.localScale = Vector3.one;

        var iconImage = iconRect.GetComponent<Image>();
        Undo.RecordObject(iconImage, "Ícone");
        iconImage.sprite = IconSprite(icon);
        iconImage.color = TextColor;
        iconImage.raycastTarget = false;
        iconImage.preserveAspect = true;
        return image;
    }

    static void SetReferences(Object target, string field, params Object[] values)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null) { Warn(field); return; }
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedProperties();
    }

    static Object ReferenceOf(Object source, string field)
    {
        SerializedProperty property = new SerializedObject(source).FindProperty(field);
        if (property == null) { Warn(field); return null; }
        return property.objectReferenceValue;
    }

    static void BuildTokenVision(Transform root, MapFog fog)
    {
        Transform info = Find(root, "TokenInfoPanel");
        var panel = root.GetComponentInChildren<TokenInfoPanel>(true);
        if (info == null || panel == null)
        {
            Debug.LogWarning("UIStyleTool: TokenInfoPanel não encontrado; a visão do token ficou fora do painel.");
            return;
        }

        Transform visionText = CreateText(info, "VisionText", "Visão: 3 m em volta e cone de 120° até 18 m", 18, false);
        var visionLabel = visionText.GetComponent<TMP_Text>();
        Undo.RecordObject(visionLabel, "Texto da visão");
        visionLabel.textWrappingMode = TextWrappingModes.Normal;

        RectTransform row = FindOrCreateChild(info, "VisionRow", typeof(HorizontalLayoutGroup));
        var rowLayout = row.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(rowLayout, "Linha da visão");
        rowLayout.spacing = 6f;
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = true;
        rowLayout.childForceExpandHeight = false;

        TMP_InputField near = VisionColumn(row, "Near", "Perto (m)");
        TMP_InputField angle = VisionColumn(row, "Angle", "Ângulo (°)");
        TMP_InputField range = VisionColumn(row, "Range", "Alcance (m)");

        Transform owner = info.Find("OwnerDropdown");
        int index = owner != null ? owner.GetSiblingIndex() + 1 : 0;
        MoveTo(visionText, info, index);
        MoveTo(row, info, index + 1);

        SetReference(panel, "fog", fog);
        SetReference(panel, "visionText", visionLabel);
        SetReference(panel, "visionControls", row.gameObject);
        SetReference(panel, "nearField", near);
        SetReference(panel, "angleField", angle);
        SetReference(panel, "rangeField", range);

        RoundCorners(info);
    }

    static TMP_InputField VisionColumn(Transform row, string name, string label)
    {
        RectTransform column = FindOrCreateChild(row, name, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        var layout = column.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(layout, "Coluna da visão");
        layout.spacing = 2f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        var element = column.GetComponent<LayoutElement>();
        Undo.RecordObject(element, "Coluna da visão");
        element.preferredWidth = 0f;
        element.flexibleWidth = 1f;

        Transform caption = CreateText(column, "Label", label, 14, false);
        SecondaryText(caption, false);
        Transform field = CreateInput(column, "Input");
        StyleDarkInput(field, "");
        MoveTo(caption, column, 0);
        MoveTo(field, column, 1);
        return field.GetComponent<TMP_InputField>();
    }

    static Transform CreateInput(Transform parent, string name)
    {
        Transform field = parent.Find(name);
        if (field != null) return field;

        var resources = new TMP_DefaultControls.Resources
        {
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd")
        };
        GameObject created = TMP_DefaultControls.CreateInputField(resources);
        created.name = name;
        Undo.RegisterCreatedObjectUndo(created, "Criar " + name);
        foreach (Transform part in created.GetComponentsInChildren<Transform>(true))
            part.gameObject.layer = parent.gameObject.layer;
        created.transform.SetParent(parent, false);
        return created.transform;
    }

    static void RenameChild(Transform parent, string oldName, string newName)
    {
        Transform old = parent.Find(oldName);
        if (old == null || parent.Find(newName) != null) return;
        Undo.RecordObject(old.gameObject, "Renomear");
        old.name = newName;
    }

    static T GetOrAddComponent<T>(GameObject target) where T : Component
    {
        var component = target.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(target);
    }

    static void WireFloatClick(Transform target, UnityAction<float> action, float value)
    {
        var click = target.GetComponent<Button>();
        Undo.RecordObject(click, "Ação do botão");
        while (click.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(click.onClick, 0);
        UnityEventTools.AddFloatPersistentListener(click.onClick, action, value);
    }

    static void FixedWidth(Transform target, float width)
    {
        var element = target.GetComponent<LayoutElement>();
        if (element == null) element = Undo.AddComponent<LayoutElement>(target.gameObject);
        Undo.RecordObject(element, "Largura");
        element.preferredWidth = width;
        element.flexibleWidth = 0f;
    }

    static void AddToLayoutReset(PanelWindow window)
    {
        var reset = Object.FindAnyObjectByType<PanelLayoutReset>(FindObjectsInactive.Include);
        if (reset == null) { Warn("PanelLayoutReset"); return; }

        var serialized = new SerializedObject(reset);
        SerializedProperty list = serialized.FindProperty("windows");
        for (int i = 0; i < list.arraySize; i++)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == window) return;
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = window;
        serialized.ApplyModifiedProperties();
    }

    const string MusicLibraryPath = "Assets/__Project/Audio/MusicLibrary.asset";

    static MusicLibrary FindOrCreateMusicLibrary()
    {
        var library = AssetDatabase.LoadAssetAtPath<MusicLibrary>(MusicLibraryPath);
        if (library != null) return library;

        if (!AssetDatabase.IsValidFolder("Assets/__Project/Audio"))
            AssetDatabase.CreateFolder("Assets/__Project", "Audio");
        library = ScriptableObject.CreateInstance<MusicLibrary>();
        AssetDatabase.CreateAsset(library, MusicLibraryPath);
        AssetDatabase.SaveAssets();
        return library;
    }

    static void SetupMusicSource(AudioSource source)
    {
        Undo.RecordObject(source, "Fonte de música");
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
    }

    static void StyleSlider(Transform target)
    {
        var slider = target.GetComponent<Slider>();
        Undo.RecordObject(slider, "Volume");
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;

        Sprite track = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        Sprite fill = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        TintImage(target.Find("Background"), ButtonHighlighted, track);
        TintImage(target.Find("Fill Area/Fill"), AccentNormal, fill);
        TintImage(target.Find("Handle Slide Area/Handle"), TextColor, knob);
    }

    static void TintImage(Transform target, Color color, Sprite sprite)
    {
        if (target == null) return;
        var image = target.GetComponent<Image>();
        if (image == null) return;
        Undo.RecordObject(image, "Cor");
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = color;
    }

    static void WireIntClick(Transform target, UnityAction<int> action, int value)
    {
        var click = target.GetComponent<Button>();
        Undo.RecordObject(click, "Ação do botão");
        while (click.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(click.onClick, 0);
        UnityEventTools.AddIntPersistentListener(click.onClick, action, value);
    }

    static void WireClick(Transform target, UnityAction action)
    {
        var click = target.GetComponent<Button>();
        Undo.RecordObject(click, "Ação do botão");
        while (click.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(click.onClick, 0);
        UnityEventTools.AddPersistentListener(click.onClick, action);
    }

    static void AddMasterOnlyTarget(MasterOnlyGroup masterOnly, GameObject target)
    {
        var serialized = new SerializedObject(masterOnly);
        SerializedProperty targets = serialized.FindProperty("targets");
        for (int i = 0; i < targets.arraySize; i++)
            if (targets.GetArrayElementAtIndex(i).objectReferenceValue == target) return;
        targets.arraySize++;
        targets.GetArrayElementAtIndex(targets.arraySize - 1).objectReferenceValue = target;
        serialized.ApplyModifiedProperties();
    }

    static void WireClick(Transform target, ProblemReport report)
    {
        var click = target.GetComponent<Button>();
        Undo.RecordObject(click, "Ação do botão");
        while (click.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(click.onClick, 0);
        UnityEventTools.AddPersistentListener(click.onClick, new UnityAction(report.Copy));
    }

    static void SetReference(Object target, string field, Object value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null) { Warn(field); return; }
        property.objectReferenceValue = value;
        serialized.ApplyModifiedProperties();
    }

    static readonly float[] CalibrationSteps = { -10f, -1f, 1f, 10f };

    static void ApplyCalibrationRows(Transform root, Transform settings)
    {
        var panel = root.GetComponentInChildren<TableSettingsPanel>(true);
        if (panel == null) { Warn("TableSettingsPanel (script)"); return; }

        Transform pixelsLabel = Find(settings, "PixelsLabel");
        Transform offsetLabel = Find(settings, "OffsetLabel");
        Activate(pixelsLabel);
        Activate(offsetLabel);

        RectTransform pixelsRow = CreateStepRow(settings, "PixelsRow", null, new UnityAction<float>(panel.ChangePixels));
        RectTransform offsetXRow = CreateStepRow(settings, "OffsetXRow", "X", new UnityAction<float>(panel.ChangeOffsetX));
        RectTransform offsetYRow = CreateStepRow(settings, "OffsetYRow", "Y", new UnityAction<float>(panel.ChangeOffsetY));

        MoveTo(pixelsLabel, settings, 2);
        MoveTo(pixelsRow, settings, 3);
        MoveTo(offsetLabel, settings, 4);
        MoveTo(offsetXRow, settings, 5);
        MoveTo(offsetYRow, settings, 6);
    }

    static void Activate(Transform target)
    {
        if (target == null || target.gameObject.activeSelf) return;
        Undo.RecordObject(target.gameObject, "Mostrar calibração");
        target.gameObject.SetActive(true);
    }

    static RectTransform CreateStepRow(Transform parent, string name, string prefix, UnityAction<float> action)
    {
        RectTransform row = FindOrCreateChild(parent, name, typeof(HorizontalLayoutGroup));
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Linha de calibração");
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        SetPreferredHeight(row, 40);

        if (prefix != null)
        {
            Transform axis = CreateText(row, "Axis", prefix, 18, true);
            var axisText = axis.GetComponent<TMP_Text>();
            axisText.alignment = TextAlignmentOptions.Center;
            var axisElement = axis.GetComponent<LayoutElement>();
            if (axisElement == null) axisElement = Undo.AddComponent<LayoutElement>(axis.gameObject);
            else Undo.RecordObject(axisElement, "Largura");
            axisElement.preferredWidth = 24f;
            axisElement.flexibleWidth = 0f;
            axis.SetSiblingIndex(0);
        }

        for (int i = 0; i < CalibrationSteps.Length; i++)
        {
            float step = CalibrationSteps[i];
            string label = step > 0f ? $"+{step:0}" : $"{step:0}";
            Transform button = CreateButton(row, "Step" + i, label);

            var click = button.GetComponent<Button>();
            Undo.RecordObject(click, "Ação do botão");
            while (click.onClick.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(click.onClick, 0);
            UnityEventTools.AddFloatPersistentListener(click.onClick, action, step);
        }

        return row;
    }

    static Transform CreateButton(Transform parent, string name, string label)
    {
        RectTransform rect = FindOrCreateChild(parent, name, typeof(Image), typeof(Button));

        var button = rect.GetComponent<Button>();
        Undo.RecordObject(button, "Botão");
        button.targetGraphic = rect.GetComponent<Image>();

        var text = (RectTransform)CreateText(rect, "Text", label, 18, false);
        Undo.RecordObject(text, "Texto do botão");
        text.anchorMin = Vector2.zero;
        text.anchorMax = Vector2.one;
        text.offsetMin = Vector2.zero;
        text.offsetMax = Vector2.zero;

        StyleButton(rect, ButtonNormal, ButtonHighlighted, 40, 18, label);

        var element = rect.GetComponent<LayoutElement>();
        Undo.RecordObject(element, "Largura");
        element.flexibleWidth = 1f;
        return rect;
    }

    static void MoveTo(Transform target, Transform parent, int index)
    {
        if (target == null) return;
        if (target.parent != parent) Undo.SetTransformParent(target, parent, "Organizar painel");
        target.SetSiblingIndex(index);
        Undo.RecordObject(target, "Organizar painel");
        target.localScale = Vector3.one;
    }

    static RectTransform FindOrCreateChild(Transform parent, string name, params System.Type[] components)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            foreach (var type in components)
                if (existing.GetComponent(type) == null) Undo.AddComponent(existing.gameObject, type);
            return existing as RectTransform;
        }

        var types = new System.Collections.Generic.List<System.Type> { typeof(RectTransform) };
        foreach (var type in components)
            if (typeof(Graphic).IsAssignableFrom(type) && !types.Contains(typeof(CanvasRenderer))) types.Add(typeof(CanvasRenderer));
        types.AddRange(components);

        var go = new GameObject(name, types.ToArray());
        Undo.RegisterCreatedObjectUndo(go, "Criar " + name);
        go.layer = parent.gameObject.layer;
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    static Transform CreateText(Transform parent, string name, string content, float size, bool bold)
    {
        RectTransform rect = FindOrCreateChild(parent, name, typeof(TextMeshProUGUI));
        var text = rect.GetComponent<TextMeshProUGUI>();
        Undo.RecordObject(text, "Texto");
        text.text = content;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        StyleText(rect, size, bold);
        return rect;
    }

    static void StyleDarkInput(Transform target, string placeholder)
    {
        if (target == null) return;
        SetPreferredHeight(target, 44);
        var image = target.GetComponent<Image>();
        if (image != null)
        {
            Undo.RecordObject(image, "Campo");
            image.color = InputColor;
        }
        var input = target.GetComponent<TMP_InputField>();
        if (input == null) return;
        if (input.textComponent != null)
        {
            Undo.RecordObject(input.textComponent, "Campo");
            input.textComponent.fontSize = 20;
            input.textComponent.color = TextColor;
        }
        if (input.placeholder is TMP_Text hint)
        {
            Undo.RecordObject(hint, "Campo");
            hint.text = placeholder;
            hint.fontSize = 20;
            hint.color = PlaceholderColor;
        }
        Undo.RecordObject(input, "Campo");
        input.caretColor = TextColor;
        input.customCaretColor = true;
    }

    static void StyleDarkDropdown(Transform target)
    {
        if (target == null) return;
        SetPreferredHeight(target, 44);
        var image = target.GetComponent<Image>();
        if (image != null)
        {
            Undo.RecordObject(image, "Lista");
            image.color = InputColor;
        }
        var dropdown = target.GetComponent<TMP_Dropdown>();
        if (dropdown != null && dropdown.captionText != null)
        {
            Undo.RecordObject(dropdown.captionText, "Lista");
            dropdown.captionText.fontSize = 20;
            dropdown.captionText.color = TextColor;
        }
        Transform arrow = target.Find("Arrow");
        if (arrow != null && arrow.GetComponent<Image>() is Image arrowImage)
        {
            Undo.RecordObject(arrowImage, "Lista");
            arrowImage.color = TextColor;
        }
    }

    static RectTransform FindOrCreateToolbar(Transform root)
    {
        Transform existing = Find(root, "Toolbar");
        RectTransform toolbar;
        if (existing != null)
        {
            toolbar = existing as RectTransform;
        }
        else
        {
            var go = new GameObject("Toolbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Criar barra de ferramentas");
            go.layer = root.gameObject.layer;
            toolbar = go.GetComponent<RectTransform>();
            toolbar.SetParent(root, false);
        }

        var vertical = toolbar.GetComponent<VerticalLayoutGroup>();
        if (vertical != null) Undo.DestroyObjectImmediate(vertical);
        var layout = toolbar.GetComponent<HorizontalLayoutGroup>();
        if (layout == null) layout = Undo.AddComponent<HorizontalLayoutGroup>(toolbar.gameObject);
        var fitter = toolbar.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = Undo.AddComponent<ContentSizeFitter>(toolbar.gameObject);

        Undo.RecordObject(toolbar, "Barra de ferramentas");
        toolbar.SetSiblingIndex(0);
        toolbar.anchorMin = new Vector2(0.5f, 1f);
        toolbar.anchorMax = new Vector2(0.5f, 1f);
        toolbar.pivot = new Vector2(0.5f, 1f);
        toolbar.anchoredPosition = new Vector2(0f, -8f);
        toolbar.localScale = Vector3.one;

        var image = toolbar.GetComponent<Image>();
        Undo.RecordObject(image, "Barra de ferramentas");
        if (image.sprite == null) image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        image.type = Image.Type.Sliced;
        image.color = PanelColor;

        Undo.RecordObject(layout, "Barra de ferramentas");
        layout.padding = new RectOffset(6, 6, 6, 6);
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        Undo.RecordObject(fitter, "Barra de ferramentas");
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        return toolbar;
    }

    static void StyleButton(Transform target, Color normal, Color highlighted, float height, float fontSize, string label)
    {
        if (target == null) return;

        var image = target.GetComponent<Image>();
        if (image != null)
        {
            Undo.RecordObject(image, "Estilo do botão");
            if (image.sprite == null) image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }

        var button = target.GetComponent<Button>();
        if (button != null)
        {
            Undo.RecordObject(button, "Estilo do botão");
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = highlighted;
            colors.pressedColor = normal * 0.75f + new Color(0f, 0f, 0f, 0.25f);
            colors.selectedColor = normal;
            colors.disabledColor = new Color(normal.r, normal.g, normal.b, 110f / 255f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }

        SetPreferredHeight(target, height);

        var text = target.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            Undo.RecordObject(text, "Estilo do botão");
            text.enableAutoSizing = false;
            text.fontSize = fontSize;
            text.color = TextColor;
            text.alignment = TextAlignmentOptions.Center;
            if (label != null) text.text = label;
        }
    }

    static void StyleText(Transform target, float fontSize, bool bold)
    {
        if (target == null) return;
        var text = target.GetComponent<TMP_Text>();
        if (text == null) return;
        Undo.RecordObject(text, "Estilo do texto");
        text.enableAutoSizing = false;
        text.fontSize = fontSize;
        text.color = TextColor;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
    }

    static void StyleInput(Transform target, string placeholder)
    {
        if (target == null) return;
        SetPreferredHeight(target, 44);
        var input = target.GetComponent<TMP_InputField>();
        if (input == null) return;
        if (input.placeholder is TMP_Text hint)
        {
            Undo.RecordObject(hint, "Estilo do campo");
            hint.text = placeholder;
        }
        if (input.textComponent != null)
        {
            Undo.RecordObject(input.textComponent, "Estilo do campo");
            input.textComponent.fontSize = 20;
        }
    }

    static void StylePanel(Transform target)
    {
        var image = target.GetComponent<Image>();
        if (image != null)
        {
            Undo.RecordObject(image, "Estilo do painel");
            image.color = PanelColor;
        }

        var layout = target.GetComponent<VerticalLayoutGroup>();
        if (layout != null)
        {
            Undo.RecordObject(layout, "Estilo do painel");
            layout.padding = new RectOffset(14, 14, 14, 14);
            layout.spacing = 8f;
        }
    }

    static void PlaceInCorner(RectTransform rect, Vector2 corner, Vector2 position, float width)
    {
        if (rect == null) return;
        Undo.RecordObject(rect, "Posição do painel");
        rect.localScale = Vector3.one;
        rect.anchorMin = corner;
        rect.anchorMax = corner;
        rect.pivot = corner;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
    }

    static void StretchToCanvas(Transform target)
    {
        var rect = target as RectTransform;
        if (rect == null) return;
        Undo.RecordObject(rect, "Ajustar contêiner");
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    static void SetPreferredHeight(Transform target, float height)
    {
        if (target == null) return;
        var element = target.GetComponent<LayoutElement>();
        if (element == null) element = Undo.AddComponent<LayoutElement>(target.gameObject);
        else Undo.RecordObject(element, "Altura");
        element.preferredHeight = height;
    }

    static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static void Warn(string name) =>
        Debug.LogWarning($"UIStyleTool: objeto '{name}' não encontrado; essa parte foi pulada.");
}
