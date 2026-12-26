using System;
using System.Collections.Generic;
using UnityEngine;

public partial class TokenManager
{
    const int MaxSpotTries = 400;

    public CharacterSheet SheetOf(TokenView token) =>
        token == null || token.IsMark || IsClientOnly ? null : TokenSheet.Read(token.Data);

    public TokenView FindBySheet(string sheetId)
    {
        foreach (TokenView token in AllTokens())
            if (token.Data.sheet != null && token.Data.sheet.Id == sheetId) return token;
        return null;
    }

    public void CreateSheet(TokenView token)
    {
        if (token == null || token.IsMark || IsClientOnly || token.Data.sheet != null) return;
        TokenSheet.Write(token.Data, TokenSheet.FromToken(token.Data));
        PublishSheet(token);
    }

    public void PlaceSheet(CharacterSheet sheet, byte[] portrait, int count, bool hidden)
    {
        if (IsClientOnly) return;

        var takenNames = new List<string>();
        foreach (TokenView token in AllTokens()) takenNames.Add(token.Data.displayName);

        bool isCharacter = sheet.Kind == SheetKind.Character;
        List<string> names = isCharacter ? new List<string> { sheet.Name } : CopyNames.Next(sheet.Name, count, takenNames);
        Vector3 center = ScreenCenter();
        var placed = new List<TokenView>();
        foreach (string name in names)
        {
            CharacterSheet copy = SheetSerializer.Copy(sheet);
            copy.Name = name;
            if (!isCharacter) copy.Id = Guid.NewGuid().ToString();
            placed.Add(SpawnFromSheet(copy, portrait, FreeSpot(center, copy.Size), hidden, ""));
        }
        SelectAll(placed);
    }

    public void BringSheet(CharacterSheet sheet, byte[] portrait, string ownerId)
    {
        if (IsClientOnly) return;

        TokenView token = FindBySheet(sheet.Id);
        if (token == null)
        {
            SpawnFromSheet(sheet, portrait, FreeSpot(ScreenCenter(), sheet.Size), false, ownerId);
            return;
        }

        token.Data.ownerId = ownerId;
        ApplySheet(token, sheet, portrait);
    }

    TokenView SpawnFromSheet(CharacterSheet sheet, byte[] portrait, Vector3 position, bool hidden, string ownerId)
    {
        var data = new TokenData { hidden = hidden, ownerId = ownerId, Position = position };
        TokenSheet.Write(data, sheet);
        if (portrait != null) data.imageHash = images.Register(portrait);

        TokenView view = Spawn(data, null);
        RequestImage(view);
        return view;
    }

    public void ChangeSheet(TokenView token, CharacterSheet original, CharacterSheet edited, byte[] portrait)
    {
        CharacterSheet current = SheetOf(token);
        if (current == null) return;

        CharacterSheet merged = SheetMerge.Merge(original, edited, current);
        merged.Version = current.Version + 1;
        merged.UpdatedAtUtc = DateTime.UtcNow;
        ApplySheet(token, merged, portrait);
    }

    void ApplySheet(TokenView token, CharacterSheet sheet, byte[] portrait)
    {
        TokenSheet.Write(token.Data, sheet);
        token.Data.Position = RuleOf(token).Snap(token.Data.Position, token.Data.size);
        if (portrait != null)
        {
            token.Data.imageHash = images.Register(portrait);
            RequestImage(token);
        }
        PublishSheet(token);
    }

    public byte[] PortraitOf(TokenView token) =>
        images.TryGetBytes(token.Data.imageHash, out byte[] bytes) ? bytes : null;

    void PublishSheet(TokenView token)
    {
        token.Refresh();
        if (token.Network.IsSpawned) token.Network.Publish(TokenState.From(token.Data));
        TokenChanged?.Invoke(token);
    }

    Vector3 FreeSpot(Vector3 center, int size)
    {
        Vector3 spot = center;
        for (int i = 0; i < MaxSpotTries; i++)
        {
            SceneRules.ArrivalPoint(i, grid.CellSize, size, out float x, out float z);
            spot = rule.Snap(center + new Vector3(x, 0f, z), size);
            if (!IsTaken(spot, size)) break;
        }
        return spot;
    }

    bool IsTaken(Vector3 spot, int size)
    {
        foreach (TokenView token in tokens)
        {
            float reach = (token.Data.size + size) * 0.5f * grid.CellSize * 0.99f;
            if (Mathf.Abs(token.Data.x - spot.x) < reach && Mathf.Abs(token.Data.z - spot.z) < reach) return true;
        }
        return false;
    }

    static Vector3 ScreenCenter()
    {
        Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        return TablePlane.Raycast(ray, out float distance) ? ray.GetPoint(distance) : Vector3.zero;
    }
}
