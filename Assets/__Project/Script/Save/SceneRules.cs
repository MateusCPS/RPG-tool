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
        scene.InPlay = true;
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
        return scene != null && !scene.InPlay && scene != Active(table) && table.Maps.Remove(scene);
    }

    public static void Retire(MapRecord scene)
    {
        scene.InPlay = false;
        foreach (TokenRecord token in scene.Tokens) token.MovedThisRound = 0f;
    }

    public static void MoveTokens(TableDocument table, MapRecord to, Predicate<TokenRecord> travels)
    {
        GiveSpots(table, to, travels);
        int arrival = LastArrival(table) + 1;

        foreach (MapRecord from in table.Maps)
        {
            if (from == to) continue;
            foreach (TokenRecord token in from.Tokens.FindAll(travels))
            {
                SetSpot(from, token.Id, token.X, token.Z, token.Facing);
                TakeSpot(to, token);
                token.Arrival = arrival;
                to.Tokens.Add(token);
            }
            from.Tokens.RemoveAll(travels);
        }
    }

    static int LastArrival(TableDocument table)
    {
        int last = 0;
        foreach (MapRecord scene in table.Maps)
            foreach (TokenRecord token in scene.Tokens) last = Math.Max(last, token.Arrival);
        return last;
    }

    public static void GiveSpots(TableDocument table, MapRecord to, Predicate<TokenRecord> travels)
    {
        var group = new List<TokenRecord>();
        foreach (MapRecord from in table.Maps)
            if (from != to) group.AddRange(from.Tokens.FindAll(travels));

        int largest = 1;
        foreach (TokenRecord token in group) largest = Math.Max(largest, token.Size);

        var taken = new List<TokenRecord>(to.Tokens);
        var waiting = new List<TokenRecord>();
        foreach (TokenRecord token in group)
        {
            TokenSpot spot = FindSpot(to, token.Id);
            if (spot == null)
            {
                waiting.Add(token);
                continue;
            }
            if (spot.Facing < 0f) spot.Facing = token.Facing;
            taken.Add(new TokenRecord { X = spot.X, Z = spot.Z, Size = token.Size });
        }

        int next = 0;
        foreach (TokenRecord token in waiting)
        {
            float x, z;
            do ArrivalPoint(next++, to.CellSize, largest, out x, out z);
            while (IsTaken(taken, x, z, token.Size, to.CellSize));
            SetSpot(to, token.Id, x, z, token.Facing);
        }
    }

    public static void SetSpot(MapRecord scene, string id, float x, float z, float facing)
    {
        TokenSpot spot = FindSpot(scene, id);
        if (spot == null)
        {
            spot = new TokenSpot { Id = id };
            scene.Spots.Add(spot);
        }
        spot.X = x;
        spot.Z = z;
        spot.Facing = facing;
    }

    static bool IsTaken(List<TokenRecord> taken, float x, float z, int size, float cellSize)
    {
        foreach (TokenRecord token in taken)
        {
            float reach = ((token.Size + size) * 0.5f + 0.5f) * cellSize;
            if (Math.Abs(token.X - x) < reach && Math.Abs(token.Z - z) < reach) return true;
        }
        return false;
    }

    static TokenSpot FindSpot(MapRecord scene, string id) => scene.Spots.Find(spot => spot.Id == id);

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

    static void TakeSpot(MapRecord scene, TokenRecord token)
    {
        TokenSpot spot = FindSpot(scene, token.Id);
        token.X = spot.X;
        token.Z = spot.Z;
        token.Facing = spot.Facing;
        scene.Spots.Remove(spot);
    }
}
