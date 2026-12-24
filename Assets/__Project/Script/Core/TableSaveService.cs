using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public partial class TableSaveService : MonoBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] MapBoard map;
    [SerializeField] TableGrid grid;
    [SerializeField] ImageService images;
    [SerializeField] PlayerRoster roster;
    [SerializeField] MapFog fog;
    [SerializeField] InitiativeSync initiative;
    [SerializeField] float autosaveSeconds = 120f;
    [SerializeField] int tokenImageMaxSize = 512;
    [SerializeField] int thumbnailMaxSize = 256;

    TableDocument current;
    TableLibrary library;

    public event Action<string> Notice;
    public event Action CurrentChanged;

    public TableLibrary Library => library;
    public bool HasCurrent => current != null;
    public string CurrentId => current?.Id;
    public string CurrentName => current?.Name ?? "";
    public bool HasUnsavedTable => current == null && (tokens.Tokens.Count > 0 || map.ImageBytes != null);

    string LegacyPath => Path.Combine(Application.persistentDataPath, "autosave.mesa");

    void Awake()
    {
        library = new TableLibrary(Path.Combine(Application.persistentDataPath, "Mesas"));
        MigrateLegacy();    
    }

    void OnEnable() => tokens.PermissionsChanged += OnPermissionsChanged;
    void OnDisable() => tokens.PermissionsChanged -= OnPermissionsChanged;

    void OnPermissionsChanged()
    {
        if (tokens.CanManageTokens || current == null) return;
        WriteCurrent(false);
        map.SetPreparing(false);
        SetCurrent(null);
    }

    IEnumerator Start()
    {
        var wait = new WaitForSecondsRealtime(autosaveSeconds);
        while (true)
        {
            yield return wait;
            if (tokens.CanManageTokens) Save(false);
        }
    }

    public void SaveNow()
    {
        if (!tokens.CanManageTokens) return;
        if (current == null) SetCurrent(new TableDocument { Name = TableLibrary.CleanName(null) });
        Save(true);
    }

    public void LoadLast()
    {
        if (!tokens.CanManageTokens) return;

        foreach (TableEntry entry in library.List())
        {
            if (!entry.CanOpen) continue;
            Open(entry.Id);
            return;
        }
        Notice?.Invoke("Nenhuma mesa salva encontrada.");
    }
    
    public void Open(string id)
    {
        if (!tokens.CanManageTokens) return;
        SaveBeforeSwitching(id);

        try
        {
            MesaContents contents = library.Load(id);
            Apply(contents);
            SetCurrent(contents.Table);
            Notice?.Invoke(contents.FromBackup
                ? "A mesa estava danificada; abrimos a cópia anterior."
                : $"Mesa \"{current.Name}\" aberta.");
        }
        catch (FileNotFoundException)
        {
            Notice?.Invoke("A mesa não foi encontrada.");
        }
        catch (SaveTooNewException e)
        {
            Notice?.Invoke(e.Message);
        }
        catch (Exception e) when (e is SaveCorruptException || e is IOException)
        {
            Debug.LogException(e);
            Notice?.Invoke("A mesa está danificada e não há cópia anterior.");
        }
    }

    public void NewTable(string name)
    {
        if (!tokens.CanManageTokens) return;
        SaveBeforeSwitching(null);

        try
        {
            TableDocument table = library.Create(name);
            Apply(new MesaContents { Table = table });
            SetCurrent(table);
            Notice?.Invoke($"Mesa \"{table.Name}\" criada.");
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Debug.LogException(e);
            Notice?.Invoke("Não foi possível criar a mesa.");
        }
    }

    public void RenameTable(string id, string name)
    {
        try
        {
            if (current != null && current.Id == id)
            {
                current.Name = TableLibrary.CleanName(name);
                Save(false);
                CurrentChanged?.Invoke();
            }
            else library.Rename(id, name);
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Debug.LogException(e);
            Notice?.Invoke("Não foi possível renomear a mesa.");
        }
    }

    public void DeleteTable(string id)
    {
        try
        {
            library.Delete(id);
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Debug.LogException(e);
            Notice?.Invoke("Não foi possível apagar a mesa.");
            return;
        }

        if (current == null || current.Id != id) return;
        GoToScene(ActiveSceneId);
        ViewScene(ActiveSceneId);
        SetCurrent(null);
    }


    public void DuplicateTable(string id, string name)
    {
        try
        {
            if (current != null && current.Id == id) Save(false);
            library.Duplicate(id, name);
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Debug.LogException(e);
            Notice?.Invoke("Não foi possível duplicar a mesa.");
        }
    }

    public void ExportTable(string id, string name)
    {
        if (!tokens.CanManageTokens) return;

        try
        {
            if (current != null && current.Id == id) Save(false);
            if (FilePicker.SaveTable(library.Export(id), TableLibrary.FileNameOf(name)))
                Notice?.Invoke($"Mesa \"{name}\" exportada.");
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Debug.LogException(e);
            Notice?.Invoke("Não foi possível exportar a mesa.");
        }
    }

    public void ImportTable(Action<string> imported)
    {
        if (!tokens.CanManageTokens) return;
        FilePicker.PickTable((bytes, _) =>
        {
            string id = Import(bytes);
            if (id != null) imported?.Invoke(id);
        });
    }

    string Import(byte[] bytes)
    {
        if (bytes == null) return null;

        try
        {
            TableDocument table = library.Import(bytes);
            Notice?.Invoke($"Mesa \"{table.Name}\" importada.");
            return table.Id;
        }
        catch (SaveTooNewException e)
        {
            Notice?.Invoke(e.Message);
        }
        catch (SaveCorruptException)
        {
            Notice?.Invoke("Esse arquivo não é uma mesa válida.");
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Debug.LogException(e);
            Notice?.Invoke("Não foi possível importar a mesa.");
        }
        return null;
    }

    void Save(bool manual)
    {
        if (current != null && tokens.CanManageTokens) WriteCurrent(manual);
    }

    void WriteCurrent(bool manual)
    {
        try
        {
            Capture();
            MapRecord active = SceneRules.Active(current);
            sceneAssets = SceneRules.UsedAssets(current, sceneAssets);
            library.Save(current, sceneAssets, AssetOf(active.ThumbHash));
            if (manual) Notice?.Invoke($"Mesa \"{current.Name}\" salva.");
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Debug.LogException(e);
            Notice?.Invoke("Não foi possível salvar a mesa.");
        }
    }

    void SaveBeforeSwitching(string nextId)
    {
        if (current != null && current.Id != nextId) Save(false);
    }

    byte[] MakeThumbnail() =>
        map.Image != null ? ImageLoader.EncodeThumbnail(map.Image, thumbnailMaxSize) : null;

    void SetCurrent(TableDocument table)
    {
        current = table;
        viewedId = current != null ? SceneRules.EnsureActive(current).Id : "";
        tokens.SetSceneIds(viewedId, viewedId);
        CurrentChanged?.Invoke();
        ScenesChanged?.Invoke();
    }

    void MigrateLegacy()
    {
        if (!File.Exists(LegacyPath)) return;

        try
        {
            MesaContents legacy = MesaFile.Load(LegacyPath);
            library.Import(MesaArchive.Write(legacy.Table, legacy.Assets));

            string migrated = LegacyPath + ".migrado";
            if (File.Exists(migrated)) File.Delete(migrated);
            File.Move(LegacyPath, migrated);
        }
        catch (Exception e) when (IsFileProblem(e))
        {
            Debug.LogWarning($"Não foi possível trazer o autosave.mesa antigo para a biblioteca: {e.Message}");
        }
    }

    static bool IsFileProblem(Exception e) =>
        e is IOException || e is UnauthorizedAccessException || e is SaveCorruptException || e is SaveTooNewException;
}
