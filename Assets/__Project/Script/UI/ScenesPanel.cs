using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ScenesPanel : MonoBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] TableSaveService saves;
    [SerializeField] GameObject panel;
    [SerializeField] float confirmSeconds = 3f;

    [Header("Lista")]
    [SerializeField] RectTransform listContent;
    [SerializeField] SceneListItem itemTemplate;
    [SerializeField] TMP_Text hintLabel;

    [Header("Cena escolhida")]
    [SerializeField] TMP_InputField nameField;
    [SerializeField] Button goButton;
    [SerializeField] Button renameButton;
    [SerializeField] Button deleteButton;
    [SerializeField] TMP_Text deleteLabel;

    readonly List<SceneListItem> items = new List<SceneListItem>();
    InputAction closeAction;
    SceneListItem selected;
    float confirmUntil = -1f;

    void Awake()
    {
        closeAction = new InputAction("Fechar", binding: "<Keyboard>/escape");
    }

    void OnEnable()
    {
        tokens.PermissionsChanged += OnPermissionsChanged;
        saves.ScenesChanged += OnScenesChanged;
        closeAction.performed += OnClosePressed;
        closeAction.Enable();
    }

    void OnDisable()
    {
        tokens.PermissionsChanged -= OnPermissionsChanged;
        saves.ScenesChanged -= OnScenesChanged;
        closeAction.performed -= OnClosePressed;
        closeAction.Disable();
    }

    void OnDestroy() => closeAction.Dispose();

    void Start() => panel.SetActive(false);

    void Update()
    {
        if (confirmUntil < 0f || Time.unscaledTime <= confirmUntil) return;
        CancelConfirm();
    }

    void OnClosePressed(InputAction.CallbackContext _) => panel.SetActive(false);

    void OnPermissionsChanged()
    {
        if (!tokens.CanManageTokens) panel.SetActive(false);
    }

    void OnScenesChanged()
    {
        if (panel.activeSelf) Refresh(SelectedId);
    }

    public void TogglePanel()
    {
        if (!tokens.CanManageTokens) return;

        bool open = !panel.activeSelf;
        panel.SetActive(open);
        if (!open) return;

        saves.RefreshActiveScene();
        Refresh(saves.ActiveSceneId);
    }

    public void AddScene()
    {
        CancelConfirm();
        FilePicker.PickImage((bytes, fileName) =>
        {
            string id = saves.AddScene(bytes, fileName);
            if (id != null) Refresh(id);
        });
    }

    public void GoToSelected()
    {
        CancelConfirm();
        if (selected != null) saves.GoToScene(selected.SceneId);
    }

    public void RenameSelected()
    {
        CancelConfirm();
        if (selected != null) saves.RenameScene(selected.SceneId, nameField.text);
    }

    public void DeleteSelected()
    {
        if (selected == null) return;
        if (confirmUntil < 0f)
        {
            confirmUntil = Time.unscaledTime + confirmSeconds;
            deleteLabel.SetText("Confirmar?");
            return;
        }

        CancelConfirm();
        saves.DeleteScene(selected.SceneId);
    }

    string SelectedId => selected != null ? selected.SceneId : saves.ActiveSceneId;

    void CancelConfirm()
    {
        confirmUntil = -1f;
        deleteLabel.SetText("Apagar");
    }

    void Select(SceneListItem item)
    {
        if (selected != null) selected.SetSelected(false);
        selected = item;
        selected.SetSelected(true);
        nameField.SetTextWithoutNotify(item.SceneName);
        CancelConfirm();
        RefreshButtons();
    }

    void Refresh(string selectedId)
    {
        selected = null;
        IReadOnlyList<MapRecord> scenes = saves.Scenes;
        while (items.Count < scenes.Count) items.Add(Instantiate(itemTemplate, listContent));

        for (int i = 0; i < items.Count; i++)
        {
            bool used = i < scenes.Count;
            items[i].gameObject.SetActive(used);
            if (!used) continue;

            MapRecord scene = scenes[i];
            items[i].Show(scene, saves.ThumbnailOf(scene), InfoOf(scene), Select);
            if (scene.Id == selectedId) selected = items[i];
        }

        if (selected == null) selected = ItemOf(saves.ActiveSceneId);

        if (selected != null) selected.SetSelected(true);
        nameField.SetTextWithoutNotify(selected != null ? selected.SceneName : "");
        hintLabel.SetText(scenes.Count == 0
            ? "Nenhuma mesa aberta. Nova cena salva a mesa atual e cria a cena."
            : "Os tokens dos jogadores vão junto. Os outros ficam na cena.");
        CancelConfirm();
        RefreshButtons();
    }

    SceneListItem ItemOf(string sceneId)
    {
        foreach (SceneListItem item in items)
            if (item.gameObject.activeSelf && item.SceneId == sceneId) return item;
        return null;
    }

    string InfoOf(MapRecord scene)
    {
        if (scene.Id == saves.ActiveSceneId) return "O grupo está aqui";
        string count = scene.Tokens.Count == 1 ? "1 token" : $"{scene.Tokens.Count} tokens";
        return scene.TimeOfDay == (int)TimeOfDay.Night ? count + ", noite" : count;
    }

    void RefreshButtons()
    {
        bool elsewhere = selected != null && selected.SceneId != saves.ActiveSceneId;
        goButton.interactable = elsewhere;
        deleteButton.interactable = elsewhere;
        renameButton.interactable = selected != null;
    }
}
