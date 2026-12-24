using System;
using System.Collections.Generic;

public class SceneStates<T> where T : class, IEquatable<T>
{
    readonly Dictionary<string, T> scenes = new Dictionary<string, T>();
    readonly Dictionary<ulong, T> sent = new Dictionary<ulong, T>();
    readonly List<string> closed = new List<string>();

    public IEnumerable<T> All => scenes.Values;

    public bool Has(string sceneId) => scenes.ContainsKey(sceneId);

    public void Set(string sceneId, T state) => scenes[sceneId] = state;

    public void KeepOnly(Predicate<string> inPlay)
    {
        closed.Clear();
        foreach (string sceneId in scenes.Keys)
            if (!inPlay(sceneId)) closed.Add(sceneId);
        foreach (string sceneId in closed) scenes.Remove(sceneId);
    }

    public void Ask(ulong clientId) => sent[clientId] = null;

    public void Forget(ulong clientId) => sent.Remove(clientId);

    public void ForgetAll() => sent.Clear();

    public bool TryTakeUnsent(ulong clientId, string sceneId, out T state)
    {
        state = null;
        if (sceneId == null || !sent.TryGetValue(clientId, out T last)) return false;
        if (!scenes.TryGetValue(sceneId, out state) || state.Equals(last)) return false;
        sent[clientId] = state;
        return true;
    }
}
