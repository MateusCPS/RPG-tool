using UnityEngine;

public static class MapTileCutter
{
    public static byte[] Cut(Texture source, MapTileLayout layout, int index, Texture2D tile, int jpgQuality)
    {
        layout.GetRect(index, out int x, out int y, out int width, out int height);
        if (tile.width != width || tile.height != height) tile.Reinitialize(width, height);

        RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

        var scale = new Vector2((float)width / source.width, (float)height / source.height);
        var offset = new Vector2((float)x / source.width, (float)y / source.height);
        Graphics.Blit(source, target, scale, offset);

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        tile.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(target);

        return tile.EncodeToJPG(jpgQuality);
    }
}
