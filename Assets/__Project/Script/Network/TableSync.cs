using UnityEngine;
using Unity.Netcode;
using Unity.Collections;

public class TableSync : NetworkBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] TableGrid grid;
    [SerializeField] MapBoard map;
    [SerializeField] ImageService images;
    [SerializeField] int previewSize = 128;

    readonly NetworkVariable<TableState> state = new NetworkVariable<TableState>();
    string mapHash = "";
    string previewHash = "";
    Vector2Int mapSize;
    string appliedMapHash = "";
    bool showingPreview;
    bool showingFull;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            tokens.ModeChanged += Publish;
            tokens.CombatChanged += Publish;
            grid.VisibilityChanged += Publish;
            map.MapChanged += OnMapChanged;
            map.CalibrationChanged += Publish;
            OnMapChanged();
            return;
        }

        state.OnValueChanged += OnStateChanged;
        appliedMapHash = null;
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
            return;
        }

        state.OnValueChanged -= OnStateChanged;
        appliedMapHash = null;
        map.ResetToDefault();
        tokens.ApplyCombat(false, 0);
    }

    void OnMapChanged()
    {
        if (map.ImageBytes != null)
        {
            mapHash = images.Register(map.ImageBytes);
            previewHash = images.Register(ImageLoader.EncodeThumbnail(map.Image, previewSize));
            mapSize = new Vector2Int(map.Image.width, map.Image.height);
        }
        else
        {
            mapHash = "";
            previewHash = "";
            mapSize = Vector2Int.zero;
        }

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
            showingPreview = false;
            showingFull = false;
            if (hash.Length > 0)
            {
                string preview = table.MapPreviewHash.ToString();
                if (preview.Length > 0) images.Get(preview, texture => OnMapPreviewReady(hash, texture));
                images.Get(hash, texture => OnMapImageReady(hash, texture));
                return;
            }
            map.ResetToDefault();
        }
        ApplySettings(table);
    }

    void OnMapPreviewReady(string hash, Texture2D texture)
    {
        if (hash != appliedMapHash || showingFull || texture == null) return;

        TableState table = state.Value;
        map.SetPreview(texture, new Vector2Int(table.MapWidth, table.MapHeight));
        showingPreview = true;
        ApplySettings(table);
    }

    void OnMapImageReady(string hash, Texture2D texture)
    {
        if (hash != appliedMapHash) return;
        if (texture != null)
        {
            if (showingPreview) map.ReplaceImage(texture);
            else map.SetImage(texture, "", false);
            showingFull = true;
        }
        ApplySettings(state.Value);
    }

    void ApplySettings(TableState table)
    {
        map.SetCalibration(table.PixelsPerCell, new Vector2(table.OffsetX, table.OffsetY));
        grid.SetVisible(table.GridVisible);
        tokens.SetMode((TokenManager.MovementMode)table.Mode);
        tokens.ApplyCombat(table.CombatActive, table.Round);
    }
}
