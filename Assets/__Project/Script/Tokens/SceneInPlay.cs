using System.Collections.Generic;

public class SceneInPlay
{
    public SceneInPlay(string id, IGridArea area, SceneVision vision)
    {
        Id = id;
        Area = area;
        Vision = vision;
    }

    public string Id { get; }
    public List<TokenView> Tokens { get; } = new List<TokenView>();
    public IGridArea Area { get; }
    public SceneVision Vision { get; }
    public IMovementRule Rule { get; set; }
}
