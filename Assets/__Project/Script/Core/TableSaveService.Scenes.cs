using System;
using System.Collections.Generic;
using UnityEngine;

public partial class TableSaveService
{
    static readonly List<MapRecord> NoScenes = new List<MapRecord>();

    Dictionary<string, byte[]> sceneAssets = new Dictionary<string, byte[]>();
    readonly Dictionary<string, string> ownerIds = new Dictionary<string, string>();

    string viewedId = "";

    public event Action ScenesChanged;

    public IReadOnlyList<MapRecord> Scenes => current != null ? current.Maps : NoScenes;
    public string ActiveSceneId => current?.ActiveMapId ?? "";
    public string ViewedSceneId => viewedId;
    public bool Preparing => ViewedScene != null && !ViewedScene.InPlay;
    public bool IsSplit
    {
        get
        {
            int count = 0;
            foreach (MapRecord scene in Scenes)
                if (scene.InPlay) count++;
            return count > 1;
        }
    }
    MapRecord ViewedScene => current != null ? SceneRules.Find(current, viewedId) : null;

    public void RefreshScenes()
    {
        if (current != null && tokens.CanManageTokens) Capture();
    }

    public byte[] ThumbnailOf(MapRecord scene) => AssetOf(scene.ThumbHash);

    public string PlayersIn(MapRecord scene)
    {
        var names = new List<string>();
        foreach (TokenRecord token in scene.Tokens)
            if (HasOwner(token)) names.Add(token.Name);
        return string.Join(", ", names);
    }

    public string NextSceneInPlay()
    {
        if (Preparing) return ActiveSceneId;

        int start = current != null ? current.Maps.IndexOf(ViewedScene) : -1;
        for (int i = 1; start >= 0 && i < current.Maps.Count; i++)
        {
            MapRecord scene = current.Maps[(start + i) % current.Maps.Count];
            if (scene.InPlay) return scene.Id;
        }
        return ActiveSceneId;
    }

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
        if (current == null || !tokens.CanManageTokens || id == viewedId) return;
        if (SceneRules.Remove(current, id)) ScenesChanged?.Invoke();
    }

    public void ViewScene(string id)
    {
        if (current == null || !tokens.CanManageTokens) return;

        MapRecord main = SceneRules.EnsureActive(current);
        MapRecord from = SceneRules.Find(current, viewedId) ?? main;
        MapRecord to = SceneRules.Find(current, id);
        if (to == null || to == from) return;

        CaptureScreen(from);
        if (from != main && from.InPlay && !HasPlayers(from)) SceneRules.Retire(from);
        if (from.InPlay) tokens.HideScreen(fog.TakeVision());
        else tokens.ClearAll();

        ShowOnScreen(to, main);
        if (!to.InPlay) MarkArrivals(to);

        ScenesChanged?.Invoke();
        Notice?.Invoke(!to.InPlay ? $"Preparando \"{to.Name}\". Só você está vendo."
            : to == main ? $"De volta ao grupo, em \"{to.Name}\"."
            : $"Você está em \"{to.Name}\", com {PlayersIn(to)}.");
    }

    void ShowOnScreen(MapRecord scene, MapRecord main)
    {
        viewedId = scene.Id;
        map.SetPreparing(true);
        LoadBoard(scene);
        tokens.SetSceneIds(scene.Id, main.Id);
        if (!tokens.ShowScene(scene.Id)) SpawnTokens(scene, 0);
        if (scene.InPlay) map.SetPreparing(false);
    }

    public void GoToScene(string id)
    {
        MapRecord to = SceneToTake(id);
        if (to == null || (to.Id == ActiveSceneId && !IsSplit)) return;

        Take(to, null);
        Notice?.Invoke($"Grupo levado para \"{to.Name}\".");
    }

    public void TakeSelected(string id)
    {
        MapRecord to = SceneToTake(id);
        if (to == null) return;

        HashSet<string> chosen = ChosenFor(to.Id);
        if (chosen.Count == 0) return;

        Take(to, chosen);
        Notice?.Invoke(chosen.Count == 1 ? $"1 token levado para \"{to.Name}\"." : $"{chosen.Count} tokens levados para \"{to.Name}\".");
    }

    public int CountChosenFor(string sceneId) => ChosenFor(sceneId).Count;

    HashSet<string> ChosenFor(string sceneId)
    {
        var chosen = new HashSet<string>();
        bool marks = sceneId == viewedId;
        foreach (TokenView token in tokens.Selection)
            if (token.IsMark == marks) chosen.Add(token.Data.id);
        return chosen;
    }

    MapRecord SceneToTake(string id) =>
        current != null && tokens.CanManageTokens ? SceneRules.Find(current, id) : null;

    void Take(MapRecord to, HashSet<string> chosen)
    {
        ViewScene(to.Id);
        Capture();

        bool wholeGroup = chosen == null;
        if (wholeGroup) chosen = PlayerTokensInPlay();

        int alreadyThere = to.Tokens.Count;
        SceneRules.MoveTokens(current, to, token => chosen.Contains(token.Id));
        if (wholeGroup || to.Tokens.FindIndex(alreadyThere, HasOwner) >= 0) to.InPlay = true;
        if (to.InPlay) tokens.ClearMarks();
        tokens.RemoveOffScreen(chosen);

        if (wholeGroup || (to.InPlay && !HasPlayers(SceneRules.Active(current)))) current.ActiveMapId = to.Id;
        CloseEmptyScenes();

        tokens.SetSceneIds(to.Id, current.ActiveMapId);
        map.SetPreparing(!to.InPlay);
        SpawnTokens(to, alreadyThere);
        ScenesChanged?.Invoke();
    }

    void CloseEmptyScenes()
    {
        foreach (MapRecord scene in current.Maps)
        {
            if (!scene.InPlay || scene.Id == current.ActiveMapId || HasPlayers(scene)) continue;
            SceneRules.Retire(scene);
            tokens.CloseScene(scene.Id);
        }
    }

    HashSet<string> PlayerTokensInPlay()
    {
        var ids = new HashSet<string>();
        foreach (MapRecord scene in current.Maps)
        {
            if (!scene.InPlay) continue;
            foreach (TokenRecord token in scene.Tokens)
                if (HasOwner(token)) ids.Add(token.Id);
        }
        return ids;
    }

    bool HasOwner(TokenRecord token) => ownerIds.ContainsKey(token.Id) || !string.IsNullOrEmpty(token.OwnerName);

    bool HasPlayers(MapRecord scene) => scene.Tokens.Exists(HasOwner);

    void MarkArrivals(MapRecord scene)
    {
        CaptureOffScreen();
        HashSet<string> players = PlayerTokensInPlay();
        SceneRules.GiveSpots(current, scene, token => players.Contains(token.Id));
        tokens.ShowMarks(scene.Spots);
    }

    void Capture()
    {
        current.MovementMode = (int)tokens.Mode;
        current.GridVisible = grid.Visible;
        current.CombatActive = tokens.CombatActive;
        current.Round = tokens.Round;
        current.Initiative = initiative.Capture();
        current.TurnId = initiative.TurnId;

        MapRecord main = SceneRules.EnsureActive(current);
        CaptureScreen(SceneRules.Find(current, viewedId) ?? main);
        CaptureOffScreen();
    }

    void CaptureOffScreen()
    {
        foreach (SceneInPlay scene in tokens.OffScreen)
            CaptureTokens(SceneRules.Find(current, scene.Id), scene.Tokens);
    }

    void CaptureScreen(MapRecord scene)
    {
        scene.ImageHash = KeepAsset(map.ImageBytes);
        scene.ThumbHash = KeepAsset(MakeThumbnail());
        scene.TimeOfDay = (int)fog.TimeOfDay;
        scene.PixelsPerCell = map.PixelsPerCell;
        scene.OffsetX = map.OffsetPixels.x;
        scene.OffsetY = map.OffsetPixels.y;
        scene.CellSize = grid.CellSize;
        scene.Walls = fog.CaptureWalls();
        CaptureTokens(scene, tokens.Tokens);
        foreach (TokenView mark in tokens.Marks)
            SceneRules.SetSpot(scene, mark.Data.id, mark.Data.x, mark.Data.z, mark.Data.facing);
    }

    void CaptureTokens(MapRecord scene, IReadOnlyList<TokenView> views)
    {
        scene.Tokens.Clear();
        foreach (TokenView view in views)
        {
            TokenData data = view.Data;
            if (string.IsNullOrEmpty(data.ownerId)) ownerIds.Remove(data.id);
            else ownerIds[data.id] = data.ownerId;

            scene.Tokens.Add(new TokenRecord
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
                Arrival = data.arrival,
                Sheet = TokenSheet.Read(data),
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
        tokens.CloseOffScreen();

        grid.SetVisible(table.GridVisible);
        tokens.SetMode((TokenManager.MovementMode)table.MovementMode);
        tokens.ApplyCombat(table.CombatActive, table.Round);
        initiative.Restore(table.Initiative, table.TurnId);

        MapRecord scene = SceneRules.Active(table);
        if (scene != null) scene.InPlay = true;
        foreach (MapRecord other in table.Maps)
        {
            if (!other.InPlay || other == scene) continue;
            ShowOnScreen(other, scene);
            tokens.HideScreen(fog.TakeVision());
        }

        if (scene != null) ShowOnScreen(scene, scene);
        else
        {
            LoadBoard(null);
            map.SetPreparing(false);
        }
    }

    void LoadBoard(MapRecord scene)
    {
        if (scene == null)
        {
            map.ResetToDefault();
        }
        else
        {
            if (TryAsset(scene.ImageHash, out byte[] mapBytes)) map.LoadFromBytes(mapBytes, scene.Name, true);
            else map.ResetToDefault();
            map.SetCalibration(scene.PixelsPerCell, new Vector2(scene.OffsetX, scene.OffsetY));
        }

        bool night = scene != null && scene.TimeOfDay == (int)TimeOfDay.Night;
        fog.SetTimeOfDay(night ? TimeOfDay.Night : TimeOfDay.Day);
        fog.LoadWalls(scene?.Walls);
    }

    void SpawnTokens(MapRecord scene, int first)
    {
        for (int i = first; i < scene.Tokens.Count; i++) SpawnSaved(scene.Tokens[i]);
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
            arrival = record.Arrival,
            sheet = record.Sheet != null ? SheetRules.Clean(record.Sheet) : null,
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
