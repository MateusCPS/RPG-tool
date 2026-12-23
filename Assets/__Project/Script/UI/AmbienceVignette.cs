using UnityEngine;
using UnityEngine.UI;

public class AmbienceVignette : MonoBehaviour
{
    [SerializeField] TableAmbience ambience;
    [SerializeField] Image image;
    [SerializeField, Range(0f, 1f)] float nightStrength = 0.55f;
    [SerializeField] int textureSize = 128;
    [SerializeField] float innerRadius = 0.55f;
    [SerializeField] float outerRadius = 1.3f;

    Texture2D texture;
    Sprite sprite;
    float shownBlend = -1f;

    void Awake()
    {
        texture = BuildTexture();
        sprite = Sprite.Create(texture, new Rect(0f, 0f, textureSize, textureSize), new Vector2(0.5f, 0.5f));
        image.sprite = sprite;
        image.raycastTarget = false;
        image.enabled = false;
    }

    void OnDestroy()
    {
        Destroy(sprite);
        Destroy(texture);
    }

    void LateUpdate()
    {
        float blend = ambience.Blend;
        if (blend == shownBlend) return;
        shownBlend = blend;

        float alpha = nightStrength * blend;
        image.enabled = alpha > 0.001f;
        image.color = new Color(0f, 0f, 0f, alpha);
    }

    Texture2D BuildTexture()
    {
        var result = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
        result.wrapMode = TextureWrapMode.Clamp;
        result.filterMode = FilterMode.Bilinear;

        var pixels = new Color32[textureSize * textureSize];
        float half = (textureSize - 1) / 2f;
        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float t = Mathf.InverseLerp(innerRadius, outerRadius, Mathf.Sqrt(dx * dx + dy * dy));
                float a = t * t * (3f - 2f * t);
                pixels[y * textureSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        result.SetPixels32(pixels);
        result.Apply(false, true);
        return result;
    }
}
