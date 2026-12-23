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
    public bool Preparing => map.Preparing;

    public void RefreshScenes()
    {
        if (current != null && tokens.CanManageTokens) Capture();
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
        if (current == null || !tokens.CanManageTokens || id == viewedId) return;
        if (SceneRules.Remove(current, id)) ScenesChanged?.Invoke();
    }

    public void ViewScene(string id)
    {
        if (current == null || !tokens.CanManageTokens) return;

        MapRecord group = SceneRules.EnsureActive(current);
        MapRecord from = SceneRules.Find(current, viewedId) ?? group;
        MapRecord to = SceneRules.Find(current, id);
        if (to == null || to == from) return;

        CaptureScreen(from);
        if (from == group) tokens.SendGroupAway(fog.TakeVision());
        else tokens.ClearAll();
        viewedId = to.Id;

        map.SetPreparing(true);
        LoadBoard(to);
        if (to == group)
        {
            tokens.BringGroupBack();
            map.SetPreparing(false);
        }
        else
        {
            SpawnTokens(to, 0);
            MarkArrivals(group, to);
        }

        ScenesChanged?.Invoke();
        Notice?.Invoke(to == group ? $"De volta ao grupo, em \"{to.Name}\"." : $"Preparando \"{to.Name}\". Só você está vendo.");
    }

    public void GoToScene(string id)
    {
        if (current == null || !tokens.CanManageTokens) return;

        MapRecord from = SceneRules.EnsureActive(current);
        MapRecord to = SceneRules.Find(current, id);
        if (to == null || to == from) return;

        ViewScene(to.Id);
        CaptureScreen(to);
        CaptureTokens(from, tokens.Away.Tokens);

        int alreadyThere = to.Tokens.Count;
        SceneRules.MoveGroup(from, to, Travels);
        tokens.ClearAway();
        current.ActiveMapId = to.Id;
        map.SetPreparing(false);
        SpawnTokens(to, alreadyThere);

        ScenesChanged?.Invoke();
        Notice?.Invoke($"Grupo levado para \"{to.Name}\".");
    }

    bool Travels(TokenRecord token) => ownerIds.ContainsKey(token.Id);

    void MarkArrivals(MapRecord group, MapRecord scene)
    {
        CaptureTokens(group, tokens.Away.Tokens);
        SceneRules.GiveSpots(group, scene, Travels);
        tokens.ShowMarks(scene.Spots);
    }

    void Capture()
    {
        current.MovementMode = (int)tokens.Mode;
        current.GridVisible = grid.Visible;
        current.CombatActive = tokens.CombatActive;
        current.Round = tokens.Round;

        MapRecord group = SceneRules.EnsureActive(current);
        CaptureScreen(SceneRules.Find(current, viewedId) ?? group);
        if (tokens.Away != null) CaptureTokens(group, tokens.Away.Tokens);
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
        tokens.ClearAway();

        grid.SetVisible(table.GridVisible);
        tokens.SetMode((TokenManager.MovementMode)table.MovementMode);
        tokens.ApplyCombat(table.CombatActive, table.Round);

        MapRecord scene = SceneRules.Active(table);
        LoadBoard(scene);
        map.SetPreparing(false);
        if (scene != null) SpawnTokens(scene, 0);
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
