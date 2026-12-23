using System.Collections.Generic;

public class SceneInPlay
{
    public SceneInPlay(IGridArea area, SceneVision vision)
    {
        Area = area;
        Vision = vision;
    }

    public List<TokenView> Tokens { get; } = new List<TokenView>();
    public IGridArea Area { get; }
    public SceneVision Vision { get; }
    public IMovementRule Rule { get; set; }
}
