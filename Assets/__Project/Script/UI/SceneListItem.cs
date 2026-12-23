using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SceneListItem : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] Image background;
    [SerializeField] RawImage thumbnail;
    [SerializeField] AspectRatioFitter thumbnailFitter;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text infoText;
    [SerializeField] Color normalColor = new Color32(46, 46, 54, 255);
    [SerializeField] Color selectedColor = new Color32(52, 104, 190, 255);

    Texture2D thumbnailTexture;
    byte[] shownThumbnail;
    Action<SceneListItem> clicked;

    public string SceneId { get; private set; } = "";
    public string SceneName { get; private set; } = "";

    void Awake() => button.onClick.AddListener(OnClick);

    void OnDestroy()
    {
        button.onClick.RemoveListener(OnClick);
        ReleaseThumbnail();
    }

    public void Show(MapRecord scene, byte[] thumbnailBytes, string info, Action<SceneListItem> onClick)
    {
        SceneId = scene.Id;
        SceneName = scene.Name;
        clicked = onClick;

        nameText.SetText(scene.Name);
        infoText.SetText(info);
        ShowThumbnail(thumbnailBytes);
        SetSelected(false);
    }

    public void SetSelected(bool selected) => background.color = selected ? selectedColor : normalColor;

    void OnClick() => clicked?.Invoke(this);

    void ShowThumbnail(byte[] bytes)
    {
        if (bytes == shownThumbnail) return;

        ReleaseThumbnail();
        if (bytes != null)
        {
            thumbnailTexture = new Texture2D(2, 2);
            if (thumbnailTexture.LoadImage(bytes))
                thumbnailFitter.aspectRatio = (float)thumbnailTexture.width / thumbnailTexture.height;
            else
                ReleaseThumbnail();
        }

        shownThumbnail = bytes;
        thumbnail.texture = thumbnailTexture;
        thumbnail.enabled = thumbnailTexture != null;
    }

    void ReleaseThumbnail()
    {
        shownThumbnail = null;
        if (thumbnailTexture == null) return;
        Destroy(thumbnailTexture);
        thumbnailTexture = null;
    }
}
