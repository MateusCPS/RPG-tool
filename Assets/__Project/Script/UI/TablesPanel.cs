using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TablesPanel : MonoBehaviour
{
    [SerializeField] TableSaveService saves;
    [SerializeField] RectTransform listContent;
    [SerializeField] TableListItem itemTemplate;
    [SerializeField] TMP_Text currentLabel;
    [SerializeField] TMP_Text emptyLabel;
    [SerializeField] TMP_InputField nameField;
    [SerializeField] Button openButton;
    [SerializeField] TMP_Text openLabel;
    [SerializeField] Button renameButton;
    [SerializeField] Button duplicateButton;
    [SerializeField] Button deleteButton;
    [SerializeField] Button exportButton;
    [SerializeField] GameObject confirmRow;
    [SerializeField] TMP_Text confirmText;

    readonly List<TableListItem> items = new List<TableListItem>();
    TableListItem selected;
    Action pendingAction;

    void OnEnable()
    {
        saves.CurrentChanged += Refresh;
        HideConfirm();
        Refresh();
    }

    void OnDisable() => saves.CurrentChanged -= Refresh;

    public void Toggle() => gameObject.SetActive(!gameObject.activeSelf);
    public void Close() => gameObject.SetActive(false);
    public void OpenSelected()
    {
        if (selected == null || !selected.Entry.CanOpen) return;
        string id = selected.Entry.Id;

        if (id == saves.CurrentId)
            Ask("Voltar ao último salvamento desta mesa? O que mudou depois dele será perdido.", () => OpenAndClose(id));
        else
            AskIfUnsaved(() => OpenAndClose(id));
    }

    public void CreateTable()
    {
        string tableName = nameField.text;
        AskIfUnsaved(() =>
        {
            saves.NewTable(tableName);
            Close();
        });
    }

    public void RenameSelected()
    {
        if (selected == null) return;
        saves.RenameTable(selected.Entry.Id, nameField.text);
        Refresh();
    }

    public void DuplicateSelected()
    {
        if (selected == null) return;
        string tableName = nameField.text.Trim() == selected.Entry.Name ? selected.Entry.Name + " (cópia)" : nameField.text;
        saves.DuplicateTable(selected.Entry.Id, tableName);
        Refresh();
    }

    public void DeleteSelected()
    {
        if (selected == null) return;
        string id = selected.Entry.Id;
        Ask($"Apagar a mesa \"{selected.Entry.Name}\"? Isso não pode ser desfeito.", () =>
        {
            saves.DeleteTable(id);
            Refresh();
        });
    }

    public void ImportTable()
    {
        HideConfirm();
        saves.ImportTable(OnImported);
    }

    public void ExportSelected()
    {
        if (selected == null || !selected.Entry.CanOpen) return;
        HideConfirm();
        saves.ExportTable(selected.Entry.Id, selected.Entry.Name);
        Refresh();
    }

    public void Confirm()
    {
        Action action = pendingAction;
        HideConfirm();
        action?.Invoke();
    }

    public void HideConfirm()
    {
        pendingAction = null;
        confirmRow.SetActive(false);
    }

    void Ask(string message, Action action)
    {
        pendingAction = action;
        confirmText.SetText(message);
        confirmRow.SetActive(true);
    }

    void AskIfUnsaved(Action action)
    {
        if (saves.HasUnsavedTable) Ask("A mesa na tela ainda não foi salva e vai ser substituída. Continuar?", action);
        else action();
    }

    void OpenAndClose(string id)
    {
        saves.Open(id);
        Close();
    }

    void OnImported(string id)
    {
        if (isActiveAndEnabled) Refresh(id);
    }

    void Select(TableListItem item)
    {
        if (selected != null) selected.SetSelected(false);
        selected = item;
        selected.SetSelected(true);
        nameField.SetTextWithoutNotify(item.Entry.Name);
        HideConfirm();
        RefreshButtons();
    }

    void Refresh() => Refresh(selected != null ? selected.Entry.Id : saves.CurrentId);

    void Refresh(string selectedId)
    {
        selected = null;

        List<TableEntry> entries = saves.Library.List();
        while (items.Count < entries.Count) items.Add(Instantiate(itemTemplate, listContent));

        for (int i = 0; i < items.Count; i++)
        {
            bool used = i < entries.Count;
            items[i].gameObject.SetActive(used);
            if (!used) continue;

            TableEntry entry = entries[i];
            items[i].Show(entry, entry.Id == saves.CurrentId, Select);
            if (entry.Id == selectedId) selected = items[i];
        }

        if (selected != null) selected.SetSelected(true);
        nameField.SetTextWithoutNotify(selected != null ? selected.Entry.Name : "");
        currentLabel.SetText(saves.HasCurrent
            ? $"Mesa atual: {saves.CurrentName}"
            : "Nenhuma mesa aberta: o salvamento automático está parado.");
        emptyLabel.gameObject.SetActive(entries.Count == 0);
        RefreshButtons();
    }

    void RefreshButtons()
    {
        bool hasSelection = selected != null;
        bool canOpen = hasSelection && selected.Entry.CanOpen;
        openButton.interactable = canOpen;
        renameButton.interactable = canOpen;
        duplicateButton.interactable = canOpen;
        exportButton.interactable = canOpen;
        deleteButton.interactable = hasSelection;
        openLabel.SetText(hasSelection && selected.Entry.Id == saves.CurrentId ? "Recarregar" : "Abrir");
    }
}
