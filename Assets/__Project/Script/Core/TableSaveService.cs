using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class TableSaveService : MonoBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] MapBoard map;
    [SerializeField] TableGrid grid;
    [SerializeField] ImageService images;
    [SerializeField] PlayerRoster roster;
    [SerializeField] MapFog fog;
    [SerializeField] float autosaveSeconds = 120f;
    [SerializeField] int tokenImageMaxSize = 512;
    [SerializeField] int thumbnailMaxSize = 256;

    static readonly List<MapRecord> NoScenes = new List<MapRecord>();

    TableDocument current;
    TableLibrary library;

    Dictionary<string, byte[]> sceneAssets = new Dictionary<string, byte[]>();
    readonly Dictionary<string, string> ownerIds = new Dictionary<string, string>();

    public event Action<string> Notice;
    public event Action CurrentChanged;
    public event Action ScenesChanged;

    public TableLibrary Library => library;
    public bool HasCurrent => current != null;
    public string CurrentId => current?.Id;
    public string CurrentName => current?.Name ?? "";
    public bool HasUnsavedTable => current == null && (tokens.Tokens.Count > 0 || map.ImageBytes != null);

    public IReadOnlyList<MapRecord> Scenes => current != null ? current.Maps : NoScenes;
    public string ActiveSceneId => current?.ActiveMapId ?? "";

    string LegacyPath => Path.Combine(Application.persistentDataPath, "autosave.mesa");

    void Awake()
    {
        library = new TableLibrary(Path.Combine(Application.persistentDataPath, "Mesas"));
        MigrateLegacy();    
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

        if (current != null && current.Id == id) SetCurrent(null);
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

    public void RefreshActiveScene()
    {
        if (current != null && tokens.CanManageTokens) CaptureScene(SceneRules.EnsureActive(current));
    }

    public byte[] ThumbnailOf(MapRecord scene) => AssetOf(scene.ThumbHash);

    public string AddScene(byte[] image, string fileName)
    {
        if (!tokens.CanManageTokens || image == null) return null;
        if (current == null) SaveNow();
        if (current == null) return null;

        Texture2D full = ImageLoader.LoadForTiles(image, map.MaxImageSize, out byte[] bytes, out Vector2Int originalSize);
        if (full == null)
        {
            Notice?.Invoke("Não foi possível abrir a imagem.");
            return null;
        }

        float scale = (float)full.width / originalSize.x;
        var scene = new MapRecord
        {
            Name = SceneRules.CleanName(current, fileName),
            ImageHash = KeepAsset(bytes),
            ThumbHash = KeepAsset(ImageLoader.EncodeThumbnail(full, thumbnailMaxSize)),
            PixelsPerCell = MapBoard.GuessPixelsPerCell(originalSize.x, originalSize.y, fileName) * scale,
            CellSize = map.CellSize,
        };
        Destroy(full);

        current.Maps.Add(scene);
        ScenesChanged?.Invoke();
        Notice?.Invoke($"Cena \"{scene.Name}\" criada.");
        return scene.Id;
    }

    public void RenameScene(string id, string name)
    {
        MapRecord scene = current != null ? SceneRules.Find(current, id) : null;
        if (scene == null || !tokens.CanManageTokens || string.IsNullOrWhiteSpace(name)) return;

        scene.Name = SceneRules.CleanName(current, name);
        ScenesChanged?.Invoke();
    }

    public void DeleteScene(string id)
    {
        if (current == null || !tokens.CanManageTokens || !SceneRules.Remove(current, id)) return;
        ScenesChanged?.Invoke();
    }

    public void GoToScene(string id)
    {
        if (current == null || !tokens.CanManageTokens) return;

        MapRecord from = SceneRules.EnsureActive(current);
        MapRecord to = SceneRules.Find(current, id);
        if (to == null || to == from) return;

        CaptureScene(from);
        SceneRules.MoveGroup(from, to, token => ownerIds.ContainsKey(token.Id));
        current.ActiveMapId = to.Id;
        ApplyScene(to);

        ScenesChanged?.Invoke();
        Notice?.Invoke($"Cena \"{to.Name}\" aberta.");
    }

    void Save(bool manual)
    {
        if (current == null || !tokens.CanManageTokens) return;

        try
        {
            MapRecord active = Capture();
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
        if (current != null) SceneRules.EnsureActive(current);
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

    MapRecord Capture()
    {
        current.MovementMode = (int)tokens.Mode;
        current.GridVisible = grid.Visible;
        current.CombatActive = tokens.CombatActive;
        current.Round = tokens.Round;

        MapRecord scene = SceneRules.EnsureActive(current);
        CaptureScene(scene);
        return scene;
    }

    void CaptureScene(MapRecord mapRecord)
    {
        mapRecord.ImageHash = KeepAsset(map.ImageBytes);
        mapRecord.ThumbHash = KeepAsset(MakeThumbnail());
        mapRecord.TimeOfDay = (int)fog.TimeOfDay;
        mapRecord.PixelsPerCell = map.PixelsPerCell;
        mapRecord.OffsetX = map.OffsetPixels.x;
        mapRecord.OffsetY = map.OffsetPixels.y;
        mapRecord.CellSize = grid.CellSize;
        mapRecord.Walls = fog.CaptureWalls();

        mapRecord.Tokens.Clear();
        foreach (TokenView view in tokens.Tokens)
        {
            TokenData data = view.Data;
            if (string.IsNullOrEmpty(data.ownerId)) ownerIds.Remove(data.id);
            else ownerIds[data.id] = data.ownerId;

            mapRecord.Tokens.Add(new TokenRecord
            {
                Id = data.id,
                Name = data.displayName,
                X = data.x,
                Z = data.z,
                Size = data.size,
                Speed = data.speed,
                Hp = data.hp,
                MaxHp = data.maxHp,
                ImageHash = data.imageHash,
                OwnerName = roster.OwnerNameOf(data.ownerId),
                Hidden = data.hidden,
                MovedThisRound = data.movedThisRound,
                Facing = data.facing,
                VisionNear = data.visionNear,
                VisionAngle = data.visionAngle,
                VisionRange = data.visionRange,
            });

            if (data.imageHash.Length > 0 && images.TryGetBytes(data.imageHash, out byte[] bytes))
                sceneAssets[data.imageHash] = bytes;
        }
    }

    string KeepAsset(byte[] bytes)
    {
        if (bytes == null) return "";
        string hash = ImageService.HashOf(bytes);
        sceneAssets[hash] = bytes;
        return hash;
    }

    byte[] AssetOf(string hash) =>
        !string.IsNullOrEmpty(hash) && sceneAssets.TryGetValue(hash, out byte[] bytes) ? bytes : null;

    void Apply(MesaContents contents)
    {
        TableDocument table = contents.Table;
        sceneAssets = contents.Assets;
        ownerIds.Clear();
        tokens.ClearAll();

        grid.SetVisible(table.GridVisible);
        tokens.SetMode((TokenManager.MovementMode)table.MovementMode);
        tokens.ApplyCombat(table.CombatActive, table.Round);
        ApplyScene(SceneRules.Active(table));
    }

    void ApplyScene(MapRecord mapRecord)
    {
        tokens.ClearAll();

        if (mapRecord == null)
        {
            map.ResetToDefault();
        }
        else
        {
            if (TryAsset(mapRecord.ImageHash, out byte[] mapBytes)) map.LoadFromBytes(mapBytes, mapRecord.Name, true);
            else map.ResetToDefault();
            map.SetCalibration(mapRecord.PixelsPerCell, new Vector2(mapRecord.OffsetX, mapRecord.OffsetY));
        }

        bool night = mapRecord != null && mapRecord.TimeOfDay == (int)TimeOfDay.Night;
        fog.SetTimeOfDay(night ? TimeOfDay.Night : TimeOfDay.Day);
        fog.LoadWalls(mapRecord?.Walls);

        if (mapRecord == null) return;
        foreach (TokenRecord record in mapRecord.Tokens) SpawnSaved(record);
    }

    void SpawnSaved(TokenRecord record)
    {
        var data = new TokenData
        {
            id = record.Id,
            displayName = record.Name,
            size = record.Size,
            speed = record.Speed,
            hp = record.Hp,
            maxHp = record.MaxHp,
            hidden = record.Hidden,
            movedThisRound = record.MovedThisRound,
            ownerId = ownerIds.TryGetValue(record.Id, out string owner) ? owner : roster.OwnerIdForName(record.OwnerName),
            facing = TokenFacing.Normalize(record.Facing),
            visionNear = TokenVision.ClampDistance(record.VisionNear),
            visionAngle = TokenVision.ClampAngle(record.VisionAngle),
            visionRange = TokenVision.ClampDistance(record.VisionRange),
        };
        data.Position = new Vector3(record.X, 0f, record.Z);

        Texture2D texture = null;
        byte[] imageBytes = null;
        if (TryAsset(record.ImageHash, out byte[] raw))
            texture = ImageLoader.LoadFromBytes(raw, tokenImageMaxSize, true, out imageBytes, out _);

        tokens.Spawn(data, texture, texture != null, imageBytes);
    }

    bool TryAsset(string hash, out byte[] bytes)
    {
        bytes = AssetOf(hash);
        if (bytes == null) return false;
        if (Hash128.Compute(bytes).ToString() == hash) return true;

        Debug.LogWarning($"Imagem {hash} da mesa salva não confere com o hash; ficou de fora.");
        bytes = null;
        return false;
    }
}
