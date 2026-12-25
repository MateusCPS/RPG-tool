using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PortraitImage : MonoBehaviour
{
    [SerializeField] RawImage image;
    [SerializeField] Image placeholder;
    [SerializeField] TMP_Text initialText;
    [SerializeField] int maxSize = 128;
    [SerializeField, Range(0f, 1f)] float placeholderSaturation = 0.45f;
    [SerializeField, Range(0f, 1f)] float placeholderBrightness = 0.7f;

    static int lastDecodeFrame = -1;

    Texture2D decoded;
    Texture shared;
    byte[] shown;
    bool waiting;

    public void Show(string displayName, byte[] bytes)
    {
        ShowPlaceholder(displayName);
        if (bytes == shown && shared == null) return;

        Release();
        shown = bytes;
        waiting = bytes != null;
    }

    public void Show(string displayName, Texture texture)
    {
        ShowPlaceholder(displayName);
        if (texture == shared && shown == null) return;

        Release();
        shared = texture;
        ShowTexture(texture);
    }

    void Update()
    {
        if (!waiting || Time.frameCount == lastDecodeFrame) return;
        lastDecodeFrame = Time.frameCount;
        waiting = false;
        decoded = Decode(shown);
        ShowTexture(decoded);
    }

    void OnDestroy() => Release();

    void ShowPlaceholder(string displayName)
    {
        initialText.SetText(TokenView.Initial(displayName));
        placeholder.color = Color.HSVToRGB(TokenView.PlaceholderHue(displayName), placeholderSaturation, placeholderBrightness);
    }

    void ShowTexture(Texture texture)
    {
        image.texture = texture;
        image.enabled = texture != null;
    }

    void Release()
    {
        shown = null;
        shared = null;
        waiting = false;
        ShowTexture(null);
        if (decoded != null) Destroy(decoded);
        decoded = null;
    }

    Texture2D Decode(byte[] bytes)
    {
        var full = new Texture2D(2, 2);
        if (!full.LoadImage(bytes))
        {
            Destroy(full);
            return null;
        }

        if (Mathf.Max(full.width, full.height) <= maxSize) return full;
        Texture2D small = ImageLoader.Shrink(full, maxSize);
        Destroy(full);
        return small;
    }
}
