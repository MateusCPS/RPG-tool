using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static partial class UIStyleTool
{
    [MenuItem("Tools/Mesa Virtual/Montar cenas")]
    static void SetupScenes()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        Canvas canvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;
        var saves = Object.FindAnyObjectByType<TableSaveService>(FindObjectsInactive.Include);
        var tokens = Object.FindAnyObjectByType<TokenManager>(FindObjectsInactive.Include);
        var tableSync = Object.FindAnyObjectByType<TableSync>(FindObjectsInactive.Include);
        var fogSync = Object.FindAnyObjectByType<FogSync>(FindObjectsInactive.Include);
        var visibility = Object.FindAnyObjectByType<TokenVisibility>(FindObjectsInactive.Include);
        if (canvas == null || saves == null || tokens == null || tableSync == null || fogSync == null || visibility == null)
        {
            Debug.LogError("UIStyleTool: Canvas, TableSaveService, TokenManager, TableSync, FogSync ou TokenVisibility não encontrados.");
            return;
        }

        Undo.SetCurrentGroupName("Montar cenas");
        int group = Undo.GetCurrentGroup();
        Transform root = canvasObject.transform;

        RectTransform panelRoot = FindOrCreateChild(root, "Scenes", typeof(ScenesPanel));
        StretchToCanvas(panelRoot);
        var panel = panelRoot.GetComponent<ScenesPanel>();

        Transform tables = root.Find("TablesPanel");
        if (tables != null && panelRoot.GetSiblingIndex() > tables.GetSiblingIndex())
            MoveTo(panelRoot, root, tables.GetSiblingIndex());

        RectTransform window = FindOrCreateChild(panelRoot, "ScenesWindow", typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        StylePanel(window);
        PlaceInCorner(window, new Vector2(0f, 1f), new Vector2(16f, BelowToolbar), 380f);
        var windowLayout = window.GetComponent<VerticalLayoutGroup>();
        Undo.RecordObject(windowLayout, "Janela de cenas");
        windowLayout.childControlWidth = true;
        windowLayout.childControlHeight = true;
        windowLayout.childForceExpandWidth = true;
        windowLayout.childForceExpandHeight = false;
        var fitter = window.GetComponent<ContentSizeFitter>();
        Undo.RecordObject(fitter, "Janela de cenas");
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Transform title = CreateText(window, "Title", "Cenas", 20, true);

        RectTransform list = TableList(window, out RectTransform content);
        var listSize = list.GetComponent<LayoutElement>();
        Undo.RecordObject(listSize, "Lista de cenas");
        listSize.preferredHeight = 300f;
        listSize.flexibleHeight = 0f;
        SceneListItem template = SceneItemTemplate(content);

        RectTransform mainRow = ButtonRow(window, "MainRow");
        Transform viewButton = CreateButton(mainRow, "ViewButton", "Preparar");
        Transform goButton = CreateButton(mainRow, "GoButton", "Levar o grupo");
        StyleButton(viewButton, ButtonNormal, ButtonHighlighted, 44, 18, "Preparar");
        StyleButton(goButton, AccentNormal, AccentHighlighted, 44, 18, "Levar o grupo");

        RectTransform takeRow = ButtonRow(window, "TakeRow");
        Transform takeButton = CreateButton(takeRow, "TakeButton", "Levar escolhidos");
        StyleButton(takeButton, ButtonNormal, ButtonHighlighted, 44, 18, "Levar escolhidos");

        Transform nameField = TableNameField(window);
        StyleDarkInput(nameField, "Nome da cena");

        RectTransform editRow = ButtonRow(window, "EditRow");
        MoveTo(mainRow.Find("AddButton"), editRow, 0);
        Transform addButton = CreateButton(editRow, "AddButton", "Nova cena");
        Transform renameButton = CreateButton(editRow, "RenameButton", "Renomear");
        Transform deleteButton = CreateButton(editRow, "DeleteButton", "Apagar");
        StyleButton(addButton, ButtonNormal, ButtonHighlighted, 44, 16, "Nova cena");
        StyleButton(renameButton, ButtonNormal, ButtonHighlighted, 44, 16, "Renomear");
        StyleButton(deleteButton, DamageNormal, DamageHighlighted, 44, 16, "Apagar");
        MoveTo(viewButton, mainRow, 0);

        Transform hint = CreateText(window, "Hint", "Preparar: só você vai. Levar o grupo: os tokens dos jogadores vão junto.", 14, false);
        SecondaryText(hint, true);

        Transform[] order = { title, list, mainRow, takeRow, nameField, editRow, hint };
        for (int i = 0; i < order.Length; i++) MoveTo(order[i], window, i);

        RectTransform prepareBar = FindOrCreateChild(panelRoot, "PrepareBar", typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        StylePrepareBar(prepareBar);
        Transform prepareText = CreateText(prepareBar, "PrepareText", "Preparando: Cripta. O grupo está em Vila.", 18, false);
        Transform returnButton = CreateButton(prepareBar, "ReturnButton", "Voltar ao grupo");
        StyleButton(returnButton, AccentNormal, AccentHighlighted, 40, 18, "Voltar ao grupo");
        FixedWidth(returnButton, 210f);
        returnButton.GetComponentInChildren<TMP_Text>(true).overflowMode = TextOverflowModes.Ellipsis;
        MoveTo(prepareText, prepareBar, 0);
        MoveTo(returnButton, prepareBar, 1);

        WireClick(viewButton, new UnityAction(panel.ViewSelected));
        WireClick(returnButton, new UnityAction(panel.ReturnToGroup));
        WireClick(addButton, new UnityAction(panel.AddScene));
        WireClick(goButton, new UnityAction(panel.GoToSelected));
        WireClick(takeButton, new UnityAction(panel.TakeSelected));
        WireClick(renameButton, new UnityAction(panel.RenameSelected));
        WireClick(deleteButton, new UnityAction(panel.DeleteSelected));

        SetReference(tableSync, "visibility", visibility);
        SetReference(fogSync, "visibility", visibility);
        SetReference(fogSync, "tokens", tokens);

        SetReference(panel, "tokens", tokens);
        SetReference(panel, "saves", saves);
        SetReference(panel, "panel", window.gameObject);
        SetReference(panel, "listContent", content);
        SetReference(panel, "itemTemplate", template);
        SetReference(panel, "hintLabel", hint.GetComponent<TMP_Text>());
        SetReference(panel, "nameField", nameField.GetComponent<TMP_InputField>());
        SetReference(panel, "viewButton", viewButton.GetComponent<Button>());
        SetReference(panel, "viewLabel", viewButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(panel, "prepareBar", prepareBar.gameObject);
        SetReference(panel, "prepareLabel", prepareText.GetComponent<TMP_Text>());
        SetReference(panel, "goButton", goButton.GetComponent<Button>());
        SetReference(panel, "takeButton", takeButton.GetComponent<Button>());
        SetReference(panel, "takeLabel", takeButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(panel, "returnLabel", returnButton.GetComponentInChildren<TMP_Text>(true));
        SetReference(panel, "renameButton", renameButton.GetComponent<Button>());
        SetReference(panel, "deleteButton", deleteButton.GetComponent<Button>());
        SetReference(panel, "deleteLabel", deleteButton.GetComponentInChildren<TMP_Text>(true));

        var windows = new List<PanelWindow>();
        AddWindow(root, canvas, "ScenesWindow", "scenes", false, windows);
        foreach (PanelWindow added in windows) AddToLayoutReset(added);

        DrawLayersIcon();
        RectTransform toolbar = FindOrCreateToolbar(root);
        RectTransform items = ToolbarItems(toolbar);
        var tooltip = Object.FindAnyObjectByType<ToolbarTooltip>(FindObjectsInactive.Include);
        Transform existing = items.Find("ScenesButton");
        Transform mapButton = items.Find("LoadMap");
        int index = existing != null ? existing.GetSiblingIndex()
            : mapButton != null ? mapButton.GetSiblingIndex() + 1
            : items.childCount;
        ToolbarButton button = IconButton(items, "ScenesButton", "layers", "Cenas da mesa", Window(root, "ScenesWindow"), tooltip, index);
        WireClick(button.transform, new UnityAction(panel.TogglePanel));
        AddMasterOnly(toolbar, button.gameObject);

        RoundCorners(window);
        RoundCorners(prepareBar);
        RoundCorners(button.transform);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log("UIStyleTool: cenas montadas.");
    }

    static void StylePrepareBar(RectTransform bar)
    {
        var image = bar.GetComponent<Image>();
        Undo.RecordObject(image, "Aviso de preparo");
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        image.type = Image.Type.Sliced;
        image.color = WindowColor;
        image.raycastTarget = true;

        Undo.RecordObject(bar, "Aviso de preparo");
        bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0f);
        bar.anchoredPosition = new Vector2(0f, 16f);
        bar.localScale = Vector3.one;

        var layout = bar.GetComponent<HorizontalLayoutGroup>();
        Undo.RecordObject(layout, "Aviso de preparo");
        layout.padding = new RectOffset(18, 8, 8, 8);
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var fitter = bar.GetComponent<ContentSizeFitter>();
        Undo.RecordObject(fitter, "Aviso de preparo");
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    static SceneListItem SceneItemTemplate(RectTransform content)
    {
        TableListItem tableItem = TableItemTemplate(content);
        GameObject item = tableItem.gameObject;
        Undo.DestroyObjectImmediate(tableItem);

        var sceneItem = GetOrAddComponent<SceneListItem>(item);
        Transform thumbnail = item.transform.Find("ThumbFrame/Thumbnail");
        SetReference(sceneItem, "button", item.GetComponent<Button>());
        SetReference(sceneItem, "background", item.GetComponent<Image>());
        SetReference(sceneItem, "thumbnail", thumbnail.GetComponent<RawImage>());
        SetReference(sceneItem, "thumbnailFitter", thumbnail.GetComponent<AspectRatioFitter>());
        SetReference(sceneItem, "nameText", item.transform.Find("Texts/Name").GetComponent<TMP_Text>());
        SetReference(sceneItem, "infoText", item.transform.Find("Texts/Info").GetComponent<TMP_Text>());
        return sceneItem;
    }

    static void DrawLayersIcon()
    {
        DrawIcon("layers", new[]
        {
            new[] { new Vector2(12f, 3f), new Vector2(21f, 7.5f), new Vector2(12f, 12f), new Vector2(3f, 7.5f), new Vector2(12f, 3f) },
            new[] { new Vector2(3f, 12f), new Vector2(12f, 16.5f), new Vector2(21f, 12f) },
            new[] { new Vector2(3f, 16.5f), new Vector2(12f, 21f), new Vector2(21f, 16.5f) }
        });
    }

    static void DrawIcon(string name, Vector2[][] strokes)
    {
        const int Size = 64;
        const float Grid = 24f;
        const float HalfStroke = 1f;
        string path = $"{IconFolder}/{name}.png";
        if (System.IO.File.Exists(path)) return;

        float pixel = Grid / Size;
        var pixels = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var point = new Vector2((x + 0.5f) * pixel, Grid - (y + 0.5f) * pixel);
                float distance = float.MaxValue;
                foreach (Vector2[] stroke in strokes)
                    for (int i = 0; i + 1 < stroke.Length; i++)
                        distance = Mathf.Min(distance, DistanceToSegment(point, stroke[i], stroke[i + 1]));

                float alpha = Mathf.Clamp01((HalfStroke - distance) / pixel + 0.5f);
                pixels[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }

        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply();
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
    }

    static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 along = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(point - a, along) / along.sqrMagnitude);
        return Vector2.Distance(point, a + along * t);
    }
}
