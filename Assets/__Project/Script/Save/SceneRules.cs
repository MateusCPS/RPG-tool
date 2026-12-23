using System;
using System.Collections.Generic;

public static class SceneRules
{
    const string FirstSceneName = "Cena 1";

    const float ArrivalShift = 0.3f;

    public static MapRecord Find(TableDocument table, string id)
    {
        foreach (MapRecord scene in table.Maps)
            if (scene.Id == id) return scene;
        return null;
    }

    public static MapRecord Active(TableDocument table)
    {
        MapRecord scene = Find(table, table.ActiveMapId);
        if (scene != null) return scene;
        return table.Maps.Count > 0 ? table.Maps[0] : null;
    }

    public static MapRecord EnsureActive(TableDocument table)
    {
        MapRecord scene = Active(table);
        if (scene == null)
        {
            scene = new MapRecord { Name = FirstSceneName };
            table.Maps.Add(scene);
        }
        table.ActiveMapId = scene.Id;
        return scene;
    }

    public static string CleanName(TableDocument table, string name)
    {
        string clean = (name ?? "").Trim();
        if (clean.Length == 0) return $"Cena {table.Maps.Count + 1}";
        return clean.Length > TableLibrary.MaxNameLength ? clean.Substring(0, TableLibrary.MaxNameLength).TrimEnd() : clean;
    }

    public static bool Remove(TableDocument table, string id)
    {
        MapRecord scene = Find(table, id);
        return scene != null && scene != Active(table) && table.Maps.Remove(scene);
    }

    public static void MoveGroup(MapRecord from, MapRecord to, Predicate<TokenRecord> travels)
    {
        var group = new List<TokenRecord>();
        int largest = 1;
        foreach (TokenRecord token in from.Tokens)
        {
            if (travels(token))
            {
                group.Add(token);
                largest = Math.Max(largest, token.Size);
            }
            else token.MovedThisRound = 0f;
        }

        int arrivals = 0;
        foreach (TokenRecord token in group)
        {
            from.Tokens.Remove(token);
            Remember(from, token);

            if (!TryTakeSpot(to, token)) ArrivalPoint(arrivals++, to.CellSize, largest, out token.X, out token.Z);
            to.Tokens.Add(token);
        }
    }

    public static void ArrivalPoint(int index, float cellSize, int largestSize, out float x, out float z)
    {
        int column = 0, row = 0;
        int stepX = 1, stepZ = 0;
        int run = 1, left = 1, turns = 0;
        for (int i = 0; i < index; i++)
        {
            column += stepX;
            row += stepZ;
            if (--left > 0) continue;

            int turned = stepX;
            stepX = -stepZ;
            stepZ = turned;
            turns++;
            if (turns % 2 == 0) run++;
            left = run;
        }

        x = (column * largestSize + ArrivalShift) * cellSize;
        z = (row * largestSize + ArrivalShift) * cellSize;
    }

    public static Dictionary<string, byte[]> UsedAssets(TableDocument table, IReadOnlyDictionary<string, byte[]> all)
    {
        var used = new Dictionary<string, byte[]>();
        foreach (MapRecord scene in table.Maps)
        {
            Keep(scene.ImageHash, all, used);
            Keep(scene.ThumbHash, all, used);
            foreach (TokenRecord token in scene.Tokens) Keep(token.ImageHash, all, used);
        }
        return used;
    }

    static void Keep(string hash, IReadOnlyDictionary<string, byte[]> all, Dictionary<string, byte[]> used)
    {
        if (!string.IsNullOrEmpty(hash) && all.TryGetValue(hash, out byte[] bytes)) used[hash] = bytes;
    }

    static void Remember(MapRecord scene, TokenRecord token)
    {
        scene.Spots.RemoveAll(spot => spot.Id == token.Id);
        scene.Spots.Add(new TokenSpot { Id = token.Id, X = token.X, Z = token.Z });
    }

    static bool TryTakeSpot(MapRecord scene, TokenRecord token)
    {
        int index = scene.Spots.FindIndex(spot => spot.Id == token.Id);
        if (index < 0) return false;

        token.X = scene.Spots[index].X;
        token.Z = scene.Spots[index].Z;
        scene.Spots.RemoveAt(index);
        return true;
    }
}
