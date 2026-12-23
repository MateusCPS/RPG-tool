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

    readonly NetworkVariable<TableState> state = new NetworkVariable<TableState>();
    readonly NetworkVariable<MapTileSet> tileSet = new NetworkVariable<MapTileSet>();
    string mapHash = "";
    string previewHash = "";
    Vector2Int mapSize;
    string appliedMapHash = "";
    string previewShownFor;
    string tilesAppliedFor;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            tokens.ModeChanged += Publish;
            tokens.CombatChanged += Publish;
            grid.VisibilityChanged += Publish;
            map.MapChanged += OnMapChanged;
            map.CalibrationChanged += Publish;
            tiles.TilesReady += PublishTiles;
            OnMapChanged();
            if (!tiles.IsCutting && tiles.Hashes != null) PublishTiles();
            return;
        }

        state.OnValueChanged += OnStateChanged;
        tileSet.OnValueChanged += OnTileSetChanged;
        appliedMapHash = null;
        previewShownFor = null;
        tilesAppliedFor = null;
        Apply(state.Value);
    }


    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            tokens.ModeChanged -= Publish;
            tokens.CombatChanged -= Publish;
            grid.VisibilityChanged -= Publish;
            map.MapChanged -= OnMapChanged;
            map.CalibrationChanged -= Publish;
            tiles.TilesReady -= PublishTiles;
            return;
        }

        state.OnValueChanged -= OnStateChanged;
        tileSet.OnValueChanged -= OnTileSetChanged;
        appliedMapHash = null;
        previewShownFor = null;
        tilesAppliedFor = null;
        tiles.Clear();
        map.ResetToDefault();
        tokens.ApplyCombat(false, 0);
    }

    void OnMapChanged()
    {
        if (map.ImageBytes != null && map.PreviewBytes != null)
        {
            mapHash = ImageService.HashOf(map.ImageBytes);
            previewHash = images.Register(map.PreviewBytes);
            mapSize = map.PixelSize;
        }
        else
        {
            mapHash = "";
            previewHash = "";
            mapSize = Vector2Int.zero;
        }

        tileSet.Value = new MapTileSet();
        Publish();
    }

    void Publish()
    {
        var table = new TableState
        {
            Mode = (int)tokens.Mode,
            GridVisible = grid.Visible,
            PixelsPerCell = map.PixelsPerCell,
            OffsetX = map.OffsetPixels.x,
            OffsetY = map.OffsetPixels.y,
            MapWidth = mapSize.x,
            MapHeight = mapSize.y,
            CombatActive = tokens.CombatActive,
            Round = tokens.Round
        };
        table.MapHash.CopyFromTruncated(mapHash);
        table.MapPreviewHash.CopyFromTruncated(previewHash);
        state.Value = table;
    }

    void PublishTiles()
    {
        if (mapHash.Length == 0 || tiles.Layout == null || tiles.Hashes == null) return;

        var set = new MapTileSet { TileSize = tiles.Layout.TileSize };
        set.MapHash.CopyFromTruncated(mapHash);
        if (set.Hashes.CopyFrom(string.Join(MapTileSet.Separator.ToString(), tiles.Hashes)) != CopyError.None)
        {
            Debug.LogError($"O mapa tem ladrilhos demais para enviar ({tiles.Hashes.Count}).");
            return;
        }

        tileSet.Value = set;
    }

    void OnStateChanged(TableState previous, TableState current)
    {
        Apply(current);
    }

    void Apply(TableState table)
    {
        string hash = table.MapHash.ToString();
        if (hash != appliedMapHash)
        {
            appliedMapHash = hash;
            previewShownFor = null;
            tilesAppliedFor = null;
            tiles.Clear();
            string preview = table.MapPreviewHash.ToString();
            if (preview.Length > 0)
            {
                images.Get(preview, texture => OnMapPreviewReady(hash, texture));
                return;
            }
            map.ResetToDefault();
        }
        ApplySettings(table);
    }

    void OnMapPreviewReady(string hash, Texture2D texture)
    {
        if (hash != appliedMapHash || texture == null) return;

        TableState table = state.Value;
        map.SetPreview(texture, new Vector2Int(table.MapWidth, table.MapHeight));
        previewShownFor = hash;
        ApplySettings(table);
        TryApplyTiles();
    }

    void OnTileSetChanged(MapTileSet previous, MapTileSet current)
    {
        TryApplyTiles();
    }

    void TryApplyTiles()
    {
        MapTileSet set = tileSet.Value;
        string forMap = set.MapHash.ToString();
        if (forMap.Length == 0 || forMap != appliedMapHash) return;
        if (previewShownFor != forMap || tilesAppliedFor == forMap) return;

        TableState table = state.Value;
        string[] hashes = set.Hashes.ToString().Split(MapTileSet.Separator);
        tilesAppliedFor = forMap;
        tiles.UseRemote(table.MapWidth, table.MapHeight, set.TileSize, hashes);
    }

    void ApplySettings(TableState table)
    {
        map.SetCalibration(table.PixelsPerCell, new Vector2(table.OffsetX, table.OffsetY));
        grid.SetVisible(table.GridVisible);
        tokens.SetMode((TokenManager.MovementMode)table.Mode);
        tokens.ApplyCombat(table.CombatActive, table.Round);
    }
}
