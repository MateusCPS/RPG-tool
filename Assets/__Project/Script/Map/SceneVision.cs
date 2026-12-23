public class SceneVision
{
    readonly FogGrid grid;
    readonly CellPaint[] painted;
    readonly MapSpace space;
    readonly TokenVision fallback;

    public SceneVision(FogGrid grid, CellPaint[] painted, MapSpace space, TokenVision fallback)
    {
        this.grid = grid;
        this.painted = painted;
        this.space = space;
        this.fallback = fallback;
    }

    public bool Sees(TokenData viewer, float x, float z) => Sees(grid, painted, space, fallback, viewer, x, z);

    public static bool Sees(FogGrid grid, CellPaint[] painted, MapSpace space, TokenVision fallback, TokenData viewer, float x, float z)
    {
        TokenVision vision = VisionOf(viewer, fallback);
        if (grid == null)
            return new VisionShape(viewer.x, viewer.z, viewer.facing, vision.Near, vision.Angle, vision.Range).Contains(x, z);

        VisionShape shape = ShapeInPixels(viewer, vision, space);
        float px = space.ToPixelX(x);
        float py = space.ToPixelY(z);
        return shape.Contains(px, py) && VisionRules.ClearLine(grid, painted, shape.X, shape.Y, px, py);
    }

    public static TokenVision VisionOf(TokenData data, TokenVision fallback) =>
        TokenVision.Resolve(data.visionNear, data.visionAngle, data.visionRange, fallback);

    public static VisionShape ShapeInPixels(TokenData viewer, TokenVision vision, MapSpace space) =>
        new VisionShape(space.ToPixelX(viewer.x), space.ToPixelY(viewer.z), viewer.facing,
            space.ToPixels(vision.Near), vision.Angle, space.ToPixels(vision.Range));
}
