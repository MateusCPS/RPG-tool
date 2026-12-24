using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InitiativeCard : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] Image background;
    [SerializeField] TMP_Text valueText;
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text infoText;

    [Header("Retrato")]
    [SerializeField] RawImage portrait;
    [SerializeField] Image placeholder;
    [SerializeField] TMP_Text initialText;
    [SerializeField, Range(0f, 1f)] float placeholderSaturation = 0.45f;
    [SerializeField, Range(0f, 1f)] float placeholderBrightness = 0.7f;
    [SerializeField, Range(0f, 1f)] float hiddenAlpha = 0.4f;

    [Header("Vez e escolha")]
    [SerializeField] GameObject frame;
    [SerializeField] GameObject turnTag;
    [SerializeField] TMP_Text turnText;
    [SerializeField] Color normalColor = new Color32(46, 46, 54, 255);
    [SerializeField] Color selectedColor = new Color32(38, 66, 115, 255);

    Action<InitiativeCard> clicked;

    public string TokenId { get; private set; } = "";
    public string ImageHash { get; private set; } = "";

    void Awake() => button.onClick.AddListener(OnClick);
    void OnDestroy() => button.onClick.RemoveListener(OnClick);

    void OnClick() => clicked?.Invoke(this);

    public void Show(InitiativeEntry entry, bool isTurn, bool selected, Action<InitiativeCard> onClick)
    {
        TokenId = entry.Id;
        clicked = onClick;

        valueText.SetText("{0}", entry.Value);
        nameText.SetText(entry.Name);
        infoText.SetText(entry.Hidden ? "escondido" : entry.Away ? "outra cena" : "");
        initialText.SetText(TokenView.Initial(entry.Name));

        float alpha = entry.Hidden ? hiddenAlpha : 1f;
        Color tint = Color.HSVToRGB(TokenView.PlaceholderHue(entry.Name), placeholderSaturation, placeholderBrightness);
        placeholder.color = new Color(tint.r, tint.g, tint.b, alpha);
        portrait.color = new Color(1f, 1f, 1f, alpha);

        frame.SetActive(isTurn);
        turnTag.SetActive(isTurn);
        turnText.SetText(entry.Mine ? "Sua vez" : "Vez");
        background.color = selected ? selectedColor : normalColor;
    }

    public void SetImage(string hash, Texture2D texture)
    {
        ImageHash = hash;
        portrait.texture = texture;
        portrait.enabled = texture != null;
    }
}
