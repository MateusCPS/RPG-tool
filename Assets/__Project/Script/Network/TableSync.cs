using UnityEngine;
using Unity.Netcode;
using Unity.Collections;

public class TableSync : NetworkBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] TableGrid grid;
    [SerializeField] MapBoard map;
    [SerializeField] ImageService images;

    readonly NetworkVariable<TableState> state = new NetworkVariable<TableState>();
    string mapHash = "";
    string previewHash = "";
    Vector2Int mapSize;
    string appliedMapHash = "";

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
        if (map.ImageBytes != null && map.PreviewBytes != null)
        {
            mapHash = images.Register(map.ImageBytes);
            previewHash = images.Register(map.PreviewBytes);
            mapSize = map.PixelSize;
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
        ApplySettings(table);
    }

    void ApplySettings(TableState table)
    {
        map.SetCalibration(table.PixelsPerCell, new Vector2(table.OffsetX, table.OffsetY));
        grid.SetVisible(table.GridVisible);
        tokens.SetMode((TokenManager.MovementMode)table.Mode);
        tokens.ApplyCombat(table.CombatActive, table.Round);
    }
}
