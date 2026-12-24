using System.Collections.Generic;
using UnityEngine;

public partial class TokenManager
{
    readonly List<SceneInPlay> offScreen = new List<SceneInPlay>();

    public IReadOnlyList<SceneInPlay> OffScreen => offScreen;
    public string ScreenSceneId { get; private set; } = "";
    public string MainSceneId { get; private set; } = "";

    public bool IsInPlay(string sceneId) =>
        !IsClientOnly && ((sceneId == ScreenSceneId && !map.Preparing) || FindOffScreen(sceneId) != null);

    public void SetSceneIds(string screenId, string mainId)
    {
        ScreenSceneId = screenId;
        MainSceneId = mainId;
        TokenListChanged?.Invoke();
    }

    public void HideScreen(SceneVision vision)
    {
        if (IsClientOnly) return;

        CancelLocalActions();
        var scene = new SceneInPlay(ScreenSceneId, new GridArea(grid), vision);
        scene.Rule = CreateRule(scene.Area);
        foreach (TokenView token in tokens)
        {
            token.SetShown(false);
            scene.Tokens.Add(token);
        }
        tokens.Clear();
        offScreen.Add(scene);
        TokenListChanged?.Invoke();
    }

    public bool ShowScene(string sceneId)
    {
        SceneInPlay scene = FindOffScreen(sceneId);
        if (scene == null) return false;

        foreach (TokenView token in scene.Tokens)
        {
            token.SetShown(true);
            tokens.Add(token);
        }
        offScreen.Remove(scene);
        TokenListChanged?.Invoke();
        return true;
    }

    public void CloseScene(string sceneId)
    {
        SceneInPlay scene = FindOffScreen(sceneId);
        if (IsClientOnly || scene == null) return;

        for (int i = scene.Tokens.Count - 1; i >= 0; i--) Delete(scene.Tokens[i]);
        offScreen.Remove(scene);
        TokenListChanged?.Invoke();
    }

    public void CloseOffScreen()
    {
        ClearMarks();
        for (int i = offScreen.Count - 1; i >= 0; i--) CloseScene(offScreen[i].Id);
    }

    public void RemoveOffScreen(HashSet<string> tokenIds)
    {
        foreach (SceneInPlay scene in offScreen)
            for (int i = scene.Tokens.Count - 1; i >= 0; i--)
                if (tokenIds.Contains(scene.Tokens[i].Data.id)) Delete(scene.Tokens[i]);
    }

    public TokenView FindOnScreen(string id) => FindIn(tokens, id);

    public TokenView Find(string id)
    {
        TokenView found = FindIn(tokens, id);
        for (int i = 0; found == null && i < offScreen.Count; i++) found = FindIn(offScreen[i].Tokens, id);
        return found;
    }

    static TokenView FindIn(List<TokenView> list, string id)
    {
        foreach (TokenView token in list)
            if (token.Data.id == id) return token;
        return null;
    }

    public SceneInPlay OffScreenSceneOf(TokenView token)
    {
        foreach (SceneInPlay scene in offScreen)
            if (scene.Tokens.Contains(token)) return scene;
        return null;
    }

    SceneInPlay FindOffScreen(string sceneId) => offScreen.Find(scene => scene.Id == sceneId);

    IMovementRule RuleOf(TokenView token)
    {
        SceneInPlay scene = OffScreenSceneOf(token);
        return scene != null ? scene.Rule : rule;
    }

    List<TokenView> AllTokens()
    {
        var all = new List<TokenView>(tokens);
        foreach (SceneInPlay scene in offScreen) all.AddRange(scene.Tokens);
        return all;
    }
}
