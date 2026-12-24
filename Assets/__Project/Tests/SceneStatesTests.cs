using System.Linq;
using NUnit.Framework;

public class SceneStatesTests
{
    const ulong Ana = 1;
    const ulong Bia = 2;

    static SceneStates<string> TwoScenes()
    {
        var scenes = new SceneStates<string>();
        scenes.Set("vila", "mapa da vila");
        scenes.Set("cripta", "mapa da cripta");
        return scenes;
    }

    [Test]
    public void TryTakeUnsent_DidNotAsk_GetsNothing()
    {
        Assert.IsFalse(TwoScenes().TryTakeUnsent(Ana, "vila", out _));
    }

    [Test]
    public void TryTakeUnsent_Asked_GetsTheSceneOnlyOnce()
    {
        SceneStates<string> scenes = TwoScenes();
        scenes.Ask(Ana);

        Assert.IsTrue(scenes.TryTakeUnsent(Ana, "cripta", out string state));
        Assert.AreEqual("mapa da cripta", state);
        Assert.IsFalse(scenes.TryTakeUnsent(Ana, "cripta", out _));
    }

    [Test]
    public void TryTakeUnsent_UnknownScene_WaitsForIt()
    {
        SceneStates<string> scenes = TwoScenes();
        scenes.Ask(Ana);

        Assert.IsFalse(scenes.TryTakeUnsent(Ana, null, out _));
        Assert.IsFalse(scenes.TryTakeUnsent(Ana, "torre", out _));

        scenes.Set("torre", "mapa da torre");
        Assert.IsTrue(scenes.TryTakeUnsent(Ana, "torre", out string state));
        Assert.AreEqual("mapa da torre", state);
    }

    [Test]
    public void Set_NewState_OnlyReachesWhoIsThere()
    {
        SceneStates<string> scenes = TwoScenes();
        scenes.Ask(Ana);
        scenes.Ask(Bia);
        scenes.TryTakeUnsent(Ana, "vila", out _);
        scenes.TryTakeUnsent(Bia, "cripta", out _);

        scenes.Set("cripta", "cripta com uma porta aberta");

        Assert.IsFalse(scenes.TryTakeUnsent(Ana, "vila", out _));
        Assert.IsTrue(scenes.TryTakeUnsent(Bia, "cripta", out _));
    }

    [Test]
    public void Set_SameContent_IsNotSentAgain()
    {
        SceneStates<string> scenes = TwoScenes();
        scenes.Ask(Ana);
        scenes.TryTakeUnsent(Ana, "vila", out _);

        scenes.Set("vila", new string("mapa da vila".ToCharArray()));

        Assert.IsFalse(scenes.TryTakeUnsent(Ana, "vila", out _));
    }

    [Test]
    public void TryTakeUnsent_ChangedScene_GetsTheOtherAndThenTheFirstAgain()
    {
        SceneStates<string> scenes = TwoScenes();
        scenes.Ask(Ana);
        scenes.TryTakeUnsent(Ana, "vila", out _);

        Assert.IsTrue(scenes.TryTakeUnsent(Ana, "cripta", out _));
        Assert.IsTrue(scenes.TryTakeUnsent(Ana, "vila", out string state));
        Assert.AreEqual("mapa da vila", state);
    }

    [Test]
    public void Ask_CameBack_GetsEverythingAgain()
    {
        SceneStates<string> scenes = TwoScenes();
        scenes.Ask(Ana);
        scenes.TryTakeUnsent(Ana, "vila", out _);

        scenes.Forget(Ana);
        Assert.IsFalse(scenes.TryTakeUnsent(Ana, "vila", out _));

        scenes.Ask(Ana);
        Assert.IsTrue(scenes.TryTakeUnsent(Ana, "vila", out _));
    }

    [Test]
    public void KeepOnly_ClosedScene_IsForgotten()
    {
        SceneStates<string> scenes = TwoScenes();

        scenes.KeepOnly(id => id == "vila");

        Assert.IsTrue(scenes.Has("vila"));
        Assert.IsFalse(scenes.Has("cripta"));
        Assert.AreEqual(1, scenes.All.Count());
    }
}
