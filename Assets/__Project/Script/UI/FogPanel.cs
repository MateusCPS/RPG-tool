using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class FogPanel : MonoBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] MapFog fog;
    [SerializeField] FogBrush brush;
    [SerializeField] GameObject panel;
    [SerializeField] float confirmSeconds = 3f;

    [Header("Textos")]
    [SerializeField, FormerlySerializedAs("defaultLabel")] TMP_Text timeLabel;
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

    public void ToggleTime()
    {
        fog.SetTimeOfDay(fog.TimeOfDay == TimeOfDay.Day ? TimeOfDay.Night : TimeOfDay.Day);
        Refresh();
    }

    public void TogglePaint()
    {
        brush.Paint = brush.Paint == CellPaint.Wall ? CellPaint.None : CellPaint.Wall;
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
        timeLabel.text = fog.TimeOfDay == TimeOfDay.Day ? "Hora: Dia" : "Hora: Noite";
        paintLabel.text = brush.Paint == CellPaint.Wall ? "Pincel: Parede" : "Pincel: Borracha";
        sizeLabel.text = $"Tamanho: {brush.SizeMeters:0.#} m";
        clearLabel.text = confirmUntil < 0f ? "Limpar paredes" : "Confirmar?";
    }
}
