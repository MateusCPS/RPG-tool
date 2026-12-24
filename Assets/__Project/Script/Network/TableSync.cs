using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Unity.Collections;

public class TableSync : NetworkBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] TableGrid grid;
    [SerializeField] MapBoard map;
    [SerializeField] ImageService images;
    [SerializeField] MapTiles tiles;
    [SerializeField] TokenVisibility visibility;

    readonly NetworkVariable<TableState> state = new NetworkVariable<TableState>();
    readonly SceneStates<MapState> maps = new SceneStates<MapState>();
    readonly HashSet<string> mapsInPlay = new HashSet<string>();
    MapState shown = new MapState();
    string appliedMapHash = "";
    string previewShownFor;
    string tilesAppliedFor;

    void OnEnable()
    {
        map.MapChanged += OnScreenChanged;
        map.CalibrationChanged += OnScreenChanged;
        map.PreparingChanged += OnPreparingChanged;
        tiles.TilesReady += OnScreenChanged;
        visibility.Checked += OnVisibilityChecked;
    }

    void OnDisable()
    {
        map.MapChanged -= OnScreenChanged;
        map.CalibrationChanged -= OnScreenChanged;
        map.PreparingChanged -= OnPreparingChanged;
        tiles.TilesReady -= OnScreenChanged;
        visibility.Checked -= OnVisibilityChecked;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            tokens.ModeChanged += Publish;
            tokens.CombatChanged += Publish;
            grid.VisibilityChanged += Publish;
            NetworkManager.OnClientDisconnectCallback += maps.Forget;
            state.Value = CurrentState();
            return;
        }

        state.OnValueChanged += OnStateChanged;
        ForgetShown();
        ApplySettings(state.Value);
        AskMapRpc();
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            tokens.ModeChanged -= Publish;
            tokens.CombatChanged -= Publish;
            grid.VisibilityChanged -= Publish;
            NetworkManager.OnClientDisconnectCallback -= maps.Forget;
            maps.ForgetAll();
            return;
        }

        state.OnValueChanged -= OnStateChanged;
        ForgetShown();
        tiles.Clear();
        map.ResetToDefault();
        tokens.ApplyCombat(false, 0);
    }

    void Publish()
    {
        if (IsSpawned && IsServer) state.Value = CurrentState();
    }

    TableState CurrentState() => new TableState
    {
        Mode = (int)tokens.Mode,
        GridVisible = grid.Visible,
        CombatActive = tokens.CombatActive,
        Round = tokens.Round
    };

    void OnScreenChanged()
    {
        if (!map.Preparing) KeepScreen();
    }

    void OnPreparingChanged()
    {
        if (map.Preparing) tiles.FinishCutting();
        KeepScreen();
    }

    void KeepScreen()
    {
        if (!tokens.CanManageTokens) return;
        maps.Set(tokens.ScreenSceneId, ReadScreen());
        visibility.MarkDirty();
    }

    MapState ReadScreen()
    {
        var screen = new MapState
        {
            PixelsPerCell = map.PixelsPerCell,
            OffsetX = map.OffsetPixels.x,
            OffsetY = map.OffsetPixels.y
        };
        if (map.ImageBytes == null || map.PreviewBytes == null) return screen;

        screen.Hash.CopyFromTruncated(map.ImageHash);
        screen.PreviewHash.CopyFromTruncated(images.Register(map.PreviewBytes));
        screen.Width = map.PixelSize.x;
        screen.Height = map.PixelSize.y;
        if (tiles.TryGetReady(map.ImageHash, out string[] ready)) screen.Tiles = TileSetOf(map.ImageHash, ready);
        return screen;
    }

    MapTileSet TileSetOf(string mapHash, string[] hashes)
    {
        var set = new MapTileSet { TileSize = tiles.TileSize };
        set.MapHash.CopyFromTruncated(mapHash);
        if (set.Hashes.CopyFrom(string.Join(MapTileSet.Separator.ToString(), hashes)) == CopyError.None) return set;

        Debug.LogError($"O mapa tem ladrilhos demais para enviar ({hashes.Length}).");
        return new MapTileSet();
    }

    void OnVisibilityChecked()
    {
        if (tokens.IsInPlay(tokens.ScreenSceneId) && !maps.Has(tokens.ScreenSceneId))
            maps.Set(tokens.ScreenSceneId, ReadScreen());

        maps.KeepOnly(tokens.IsInPlay);
        mapsInPlay.Clear();
        foreach (MapState scene in maps.All) mapsInPlay.Add(scene.Hash.ToString());
        tiles.KeepOnly(mapsInPlay);

        if (!IsSpawned || !IsServer) return;

        IReadOnlyList<ulong> clients = NetworkManager.ConnectedClientsIds;
        for (int i = 0; i < clients.Count; i++)
            if (maps.TryTakeUnsent(clients[i], visibility.SceneOf(clients[i]), out MapState scene))
                ShowMapRpc(scene, RpcTarget.Single(clients[i], RpcTargetUse.Temp));
    }

    [Rpc(SendTo.Server)]
    void AskMapRpc(RpcParams rpcParams = default)
    {
        maps.Ask(rpcParams.Receive.SenderClientId);
        visibility.MarkDirty();
    }

    [Rpc(SendTo.SpecifiedInParams)]
    void ShowMapRpc(MapState scene, RpcParams rpcParams) => Apply(scene);

    void OnStateChanged(TableState previous, TableState current) => ApplySettings(current);

    void ApplySettings(TableState table)
    {
        grid.SetVisible(table.GridVisible);
        tokens.SetMode((TokenManager.MovementMode)table.Mode);
        tokens.ApplyCombat(table.CombatActive, table.Round);
    }

    void ForgetShown()
    {
        shown = new MapState();
        appliedMapHash = null;
        previewShownFor = null;
        tilesAppliedFor = null;
    }

    void Apply(MapState scene)
    {
        shown = scene;
        string hash = scene.Hash.ToString();
        if (hash != appliedMapHash)
        {
            appliedMapHash = hash;
            previewShownFor = null;
            tilesAppliedFor = null;
            tiles.Clear();
            string preview = scene.PreviewHash.ToString();
            if (preview.Length > 0)
            {
                images.Get(preview, texture => OnMapPreviewReady(hash, texture));
                return;
            }
            map.ResetToDefault();
        }
        ApplyCalibration();
        TryApplyTiles();
    }

    void OnMapPreviewReady(string hash, Texture2D texture)
    {
        if (hash != appliedMapHash || texture == null) return;
        if (previewShownFor == hash) return;

        ApplyCalibration();
        map.SetPreview(texture, new Vector2Int(shown.Width, shown.Height));
        previewShownFor = hash;
        TryApplyTiles();
    }

    void ApplyCalibration() => map.SetCalibration(shown.PixelsPerCell, new Vector2(shown.OffsetX, shown.OffsetY));

    void TryApplyTiles()
    {
        MapTileSet set = shown.Tiles;
        string forMap = set.MapHash.ToString();
        if (forMap.Length == 0 || forMap != appliedMapHash) return;
        if (previewShownFor != forMap || tilesAppliedFor == forMap) return;

        string[] hashes = set.Hashes.ToString().Split(MapTileSet.Separator);
        tilesAppliedFor = forMap;
        tiles.UseRemote(shown.Width, shown.Height, set.TileSize, hashes);
    }
}
