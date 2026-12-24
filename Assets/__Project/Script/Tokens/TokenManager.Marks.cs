using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public partial class TokenManager
{
    readonly List<TokenView> marks = new List<TokenView>();

    public IReadOnlyList<TokenView> Marks => marks;

    public int SelectedTokenCount
    {
        get
        {
            int count = 0;
            foreach (TokenView token in selection)
                if (!token.IsMark) count++;
            return count;
        }
    }

    public void ShowMarks(List<TokenSpot> spots)
    {
        ClearMarks();
        if (IsClientOnly) return;

        foreach (SceneInPlay scene in offScreen)
            foreach (TokenView token in scene.Tokens) ShowMark(token, spots);
    }

    void ShowMark(TokenView token, List<TokenSpot> spots)
    {
        if (string.IsNullOrEmpty(token.Data.ownerId)) return;
        TokenSpot spot = spots.Find(s => s.Id == token.Data.id);
        if (spot == null) return;

        var data = new TokenData
        {
            id = token.Data.id,
            displayName = token.Data.displayName,
            size = token.Data.size,
            facing = TokenFacing.Normalize(spot.Facing),
        };
        data.Position = rule.Snap(new Vector3(spot.X, 0f, spot.Z), data.size);

        TokenView mark = Instantiate(tokenPrefab, transform);
        NetworkObject networkObject = mark.Network.NetworkObject;
        Destroy(mark.Network);
        Destroy(networkObject);
        mark.InitAsMark(data, token.Image, grid.CellSize);
        marks.Add(mark);
    }

    public void ClearMarks()
    {
        foreach (TokenView mark in marks)
        {
            LetGo(mark);
            Destroy(mark.gameObject);
        }
        marks.Clear();
    }

    void SnapMarks()
    {
        foreach (TokenView mark in marks)
        {
            mark.Data.Position = rule.Snap(mark.Data.Position, mark.Data.size);
            mark.Refresh();
        }
    }

    static bool OnNetwork(TokenView token) => !token.IsMark && token.Network.IsSpawned;
}
