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
    [SerializeField] float autosaveSeconds = 120f;
    [SerializeField] int tokenImageMaxSize = 512;

    TableDocument current;

    public event Action<string> Notice;
    string SavePath => Path.Combine(Application.persistentDataPath, "autosave.mesa");

    IEnumerator Start()
    {
        var wait = new WaitForSecondsRealtime(autosaveSeconds);
        while (true)
        {
            yield return wait;
            if (tokens.CanManageTokens) Save(false);
        }
    }

    public void SaveNow() => Save(true);

    public void LoadLast()
    {
        if (!tokens.CanManageTokens) return;

        try
        {
            MesaContents contents = MesaFile.Load(SavePath);
            Apply(contents);
            Notice?.Invoke(contents.FromBackup
                ? "A mesa salva estava danificada; abrimos a cópia anterior.":
                "Mesa aberta.");
        }
        catch (FileNotFoundException)
        {
            Notice?.Invoke("Nenhuma mesa salva encontrada.");
        }
                catch (SaveTooNewException e)
        {
            Notice?.Invoke(e.Message);
        }
        catch (Exception e) when (e is SaveCorruptException || e is IOException)
        {
            Debug.LogException(e);
            Notice?.Invoke("A mesa salva está danificada e não há cópia anterior.");
        }
    }

    void Save(bool manual)
    {
        if (!tokens.CanManageTokens) return;

        var assets = new Dictionary<string, byte[]>();
        try
        {
            MesaFile.Save(SavePath, Capture(assets), assets);
            if (manual) Notice?.Invoke("Mesa salva.");
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is SaveCorruptException)
        {
            Debug.LogException(e);
            Notice?.Invoke("Não foi possível salvar a mesa.");
        }
    }

    TableDocument Capture(Dictionary<string, byte[]> assets)
    {
        current ??= new TableDocument();
        MapRecord mapRecord = current.Maps.Count > 0 ? current.Maps[0] : new MapRecord();

        current.MovementMode = (int)tokens.Mode;
        current.GridVisible = grid.Visible;
        current.CombatActive = tokens.CombatActive;
        current.Round = tokens.Round;

        mapRecord.ImageHash = "";
        if (map.ImageBytes != null)
        {
            mapRecord.ImageHash = images.Register(map.ImageBytes);
            assets[mapRecord.ImageHash] = map.ImageBytes;
        }
        mapRecord.PixelsPerCell = map.PixelsPerCell;
        mapRecord.OffsetX = map.OffsetPixels.x;
        mapRecord.OffsetY = map.OffsetPixels.y;
        mapRecord.CellSize = grid.CellSize;

        mapRecord.Tokens.Clear();
        foreach (TokenView view in tokens.Tokens)
        {
            TokenData data = view.Data;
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
            });

            if (data.imageHash.Length > 0 && images.TryGetBytes(data.imageHash, out byte[] bytes))
                assets[data.imageHash] = bytes;
        }  

        current.Maps.Clear();
        current.Maps.Add(mapRecord);
        current.ActiveMapId = mapRecord.Id;
        return current;
    }

    void Apply(MesaContents contents)
    {
        current = contents.Table;
        tokens.ClearAll();

        MapRecord mapRecord = ActiveMap(current);
        if (mapRecord != null)
        {
            if (TryAsset(contents, mapRecord.ImageHash, out byte[] mapBytes)) map.LoadFromBytes(mapBytes, mapRecord.Name);
            else map.ResetToDefault();
            map.SetCalibration(mapRecord.PixelsPerCell, new Vector2(mapRecord.OffsetX, mapRecord.OffsetY));
        }

        grid.SetVisible(current.GridVisible);
        tokens.SetMode((TokenManager.MovementMode)current.MovementMode);
        tokens.ApplyCombat(current.CombatActive, current.Round);

        if (mapRecord == null) return;
        foreach (TokenRecord record in mapRecord.Tokens) SpawnSaved(record, contents);
    }

    void SpawnSaved(TokenRecord record, MesaContents contents)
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
            ownerId = roster.OwnerIdForName(record.OwnerName),
        };
        data.Position = new Vector3(record.X, 0f, record.Z);

        Texture2D texture = null;
        byte[] imageBytes = null;
        if (TryAsset(contents, record.ImageHash, out byte[] raw))
            texture = ImageLoader.LoadFromBytes(raw, tokenImageMaxSize, true, out imageBytes, out _);

        tokens.Spawn(data, texture, texture != null, imageBytes);
    }

        static MapRecord ActiveMap(TableDocument table)
    {
        foreach (MapRecord map in table.Maps)
            if (map.Id == table.ActiveMapId) return map;
        return table.Maps.Count > 0 ? table.Maps[0] : null;
    }

    static bool TryAsset(MesaContents contents, string hash, out byte[] bytes)
    {
        bytes = null;
        if (string.IsNullOrEmpty(hash) || !contents.Assets.TryGetValue(hash, out bytes)) return false;
        if (Hash128.Compute(bytes).ToString() == hash) return true;

        Debug.LogWarning($"Imagem {hash} da mesa salva não confere com o hash; ficou de fora.");
        bytes = null;
        return false;
    }
}
