using System.IO;
using UnityEngine;

public static class ImageLoader
{
    const int JpgQuality = 85;

    public static Texture2D LoadFromFile(string path, int maxSize, bool keepAlpha, out byte[] bytes)
    {
        bytes = null;
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;

        Texture2D texture = LoadFromBytes(File.ReadAllBytes(path), maxSize, keepAlpha, out bytes, out _);
        if (texture != null) texture.name = Path.GetFileNameWithoutExtension(path);
        return texture;
    }

    public static Texture2D LoadFromBytes(byte[] original, int maxSize, bool keepAlpha, out byte[] bytes, out Vector2Int originalSize)
    {
        bytes = null;
        originalSize = Vector2Int.zero;

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
        if (!texture.LoadImage(original))
        {
            Object.Destroy(texture);
            return null;
        }

        originalSize = new Vector2Int(texture.width, texture.height);
        int longest = Mathf.Max(texture.width, texture.height);

        if(longest > maxSize)
        {
            float scale = (float)maxSize / longest;
            int width = Mathf.Max(1, Mathf.RoundToInt(texture.width * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(texture.height * scale));

            Texture2D resized = Resize(texture, width, height, true);
            Object.Destroy(texture);
            texture = resized;
            bytes = Encode(texture, keepAlpha);
        }
        else
        {
            byte[] encoded = Encode(texture, keepAlpha);
            bytes = encoded.Length < original.Length ? encoded : original;
        }

        texture.anisoLevel = 4;
        return texture;
    }

    public static byte[] MakePortrait(byte[] original, int maxSize)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(original))
        {
            Object.Destroy(texture);
            return null;
        }

        bool ready = texture.width == texture.height && texture.width <= maxSize;
        if (!ready)
        {
            Texture2D square = CropToSquare(texture, maxSize);
            Object.Destroy(texture);
            texture = square;
        }

        byte[] encoded = texture.EncodeToPNG();
        Object.Destroy(texture);
        return ready && original.Length <= encoded.Length ? original : encoded;
    }

    static Texture2D CropToSquare(Texture2D source, int maxSize)
    {
        float scale = Mathf.Min(1f, (float)maxSize / Mathf.Min(source.width, source.height));
        int width = Mathf.Max(1, Mathf.RoundToInt(source.width * scale));
        int height = Mathf.Max(1, Mathf.RoundToInt(source.height * scale));
        int side = Mathf.Min(width, height);

        Texture2D small = Resize(source, width, height, false);
        var square = new Texture2D(side, side, TextureFormat.RGBA32, false);
        square.SetPixels(small.GetPixels((width - side) / 2, height - side, side, side));
        square.Apply();
        Object.Destroy(small);
        return square;
    }

    public static Texture2D LoadForTiles(byte[] original, int maxSize, out byte[] bytes, out Vector2Int originalSize, bool alreadySaved = false)
    {
        bytes = null;
        originalSize = Vector2Int.zero;

        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(original))
        {
            Object.Destroy(texture);
            return null;
        }

        originalSize = new Vector2Int(texture.width, texture.height);
        int longest = Mathf.Max(texture.width, texture.height);

        if (longest > maxSize)
        {
            float scale = (float)maxSize / longest;
            int width = Mathf.Max(1, Mathf.RoundToInt(texture.width * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(texture.height * scale));

            Texture2D resized = Resize(texture, width, height, false);
            Object.Destroy(texture);
            texture = resized;
            bytes = texture.EncodeToJPG(JpgQuality);
        }
        else if (alreadySaved) bytes = original;
        else
        {
            byte[] encoded = texture.EncodeToJPG(JpgQuality);
            bytes = encoded.Length < original.Length ? encoded : original;
        }

        texture.Apply(false, true);
        return texture;
    }

    public static Texture2D Shrink(Texture source, int maxSize)
    {
        float scale = Mathf.Min(1f, (float)maxSize / Mathf.Max(source.width, source.height));
        int width = Mathf.Max(1, Mathf.RoundToInt(source.width * scale));
        int height = Mathf.Max(1, Mathf.RoundToInt(source.height * scale));
        return Resize(source, width, height, true);
    }

    public static byte[] EncodePng(Texture source, int maxSize)
    {
        Texture2D small = Shrink(source, maxSize);
        byte[] bytes = small.EncodeToPNG();
        Object.Destroy(small);
        return bytes;
    }

    public static byte[] EncodeThumbnail(Texture source, int maxSize)
    {
        Texture2D small = Shrink(source, maxSize);
        byte[] bytes = small.EncodeToJPG(JpgQuality);
        Object.Destroy(small);
        return bytes;
    }

    public static byte[] EncodeJpg(Texture2D texture) => texture.EncodeToJPG(JpgQuality);

    static byte[] Encode(Texture2D texture, bool keepAlpha) => 
        keepAlpha ? texture.EncodeToPNG() : texture.EncodeToJPG(JpgQuality);
    
    static Texture2D Resize(Texture source, int width, int height, bool mipChain)
    {
        Texture current = source;
        RenderTexture half = null;
        int stepWidth = source.width;
        int stepHeight = source.height;

        while (stepWidth / 2 >= width && stepHeight / 2 >= height)
        {
            stepWidth /= 2;
            stepHeight /= 2;
            RenderTexture next = RenderTexture.GetTemporary(stepWidth, stepHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(current, next);
            if (half != null) RenderTexture.ReleaseTemporary(half);
            half = next;
            current = next;
        }

        RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(current, target);
        if (half != null) RenderTexture.ReleaseTemporary(half);

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        var result = new Texture2D(width, height, TextureFormat.RGBA32, mipChain);
        result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        result.Apply();
        RenderTexture.active = previous;

        RenderTexture.ReleaseTemporary(target);
        return result;
    }
}
