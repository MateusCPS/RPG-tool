using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class FogPanel : MonoBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] MapFog fog;
    [SerializeField] FogBrush brush;
    [SerializeField] GameObject panel;
    [SerializeField] float confirmSeconds = 3f;

    [Header("Textos")]
    [SerializeField] TMP_Text defaultLabel;
    [SerializeField] TMP_Text paintLabel;
    [SerializeField] TMP_Text sizeLabel;
    [SerializeField] TMP_Text clearLabel;

    InputAction closeAction;
    float confirmUntil = -1f;

    void Awake()
    {
        closeAction = new InputAction("Fechar", binding: "<Keyboard>/escape");
    }

    void OnEnable()
    {
        tokens.PermissionsChanged += OnPermissionsChanged;
        closeAction.performed += OnClosePressed;
        closeAction.Enable();
    }

    void OnDisable()
    {
        tokens.PermissionsChanged -= OnPermissionsChanged;
        closeAction.performed -= OnClosePressed;
        closeAction.Disable();
    }

    void OnDestroy() => closeAction.Dispose();

    void Start() => SetOpen(false);

    void Update()
    {
        if (confirmUntil < 0f || Time.unscaledTime <= confirmUntil) return;
        confirmUntil = -1f;
        Refresh();
    }

    void OnClosePressed(InputAction.CallbackContext _) => SetOpen(false);

    void OnPermissionsChanged()
    {
        if (!tokens.CanManageTokens) SetOpen(false);
    }

    public void TogglePanel()
    {
        if (!tokens.CanManageTokens) return;
        SetOpen(!panel.activeSelf);
    }

    public void CycleDefault()
    {
        FogMode mode = fog.DefaultMode;
        fog.SetDefaultMode(mode == FogMode.Open ? FogMode.Outline : mode == FogMode.Outline ? FogMode.Hidden : FogMode.Open);
        Refresh();
    }

    public void CyclePaint()
    {
        FogPaint paint = brush.Paint;
        brush.Paint = paint == FogPaint.Hidden ? FogPaint.Outline
            : paint == FogPaint.Outline ? FogPaint.Open
            : paint == FogPaint.Open ? FogPaint.Default
            : FogPaint.Hidden;
        Refresh();
    }

    public void ChangeSize(float delta)
    {
        brush.ChangeSize(delta);
        Refresh();
    }

    public void ClearPaint()
    {
        if (confirmUntil < 0f)
        {
            confirmUntil = Time.unscaledTime + confirmSeconds;
            Refresh();
            return;
        }

        confirmUntil = -1f;
        fog.ClearPaint();
        Refresh();
    }

    void SetOpen(bool open)
    {
        panel.SetActive(open);
        brush.SetActive(open);
        confirmUntil = -1f;
        Refresh();
    }

    void Refresh()
    {
        defaultLabel.text = $"Névoa do mapa: {Name(fog.DefaultMode)}";
        paintLabel.text = $"Pincel: {Name(brush.Paint)}";
        sizeLabel.text = $"Tamanho: {brush.SizeMeters:0.#} m";
        clearLabel.text = confirmUntil < 0f ? "Limpar pintura" : "Confirmar?";
    }

    static string Name(FogMode mode) =>
        mode == FogMode.Open ? "Aberta" : mode == FogMode.Outline ? "Contorno" : "Oculta";

    static string Name(FogPaint paint) =>
        paint == FogPaint.Open ? "Aberta" : paint == FogPaint.Outline ? "Contorno" : paint == FogPaint.Hidden ? "Oculta" : "Borracha";
}
