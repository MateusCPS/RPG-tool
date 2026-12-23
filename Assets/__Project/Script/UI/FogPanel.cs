using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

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
    [SerializeField] TMP_Text fillLabel;
    [SerializeField] TMP_Text snapLabel;
    [SerializeField] TMP_Text hintLabel;

    [Header("Formas")]
    [SerializeField] Image[] toolButtons;
    [SerializeField] Color toolNormal = new Color32(46, 46, 54, 255);
    [SerializeField] Color toolSelected = new Color32(52, 104, 190, 255);
    [SerializeField] GameObject fillButton;
    [SerializeField] GameObject sizeRow;
    [SerializeField] GameObject finishButton;

    InputAction closeAction;
    float confirmUntil = -1f;

    void Awake()
    {
        closeAction = new InputAction("Fechar", binding: "<Keyboard>/escape");
    }

    void OnEnable()
    {
        tokens.PermissionsChanged += OnPermissionsChanged;
        fog.Committed += Refresh;
        closeAction.performed += OnClosePressed;
        closeAction.Enable();
    }

    void OnDisable()
    {
        tokens.PermissionsChanged -= OnPermissionsChanged;
        fog.Committed -= Refresh;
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

    void OnClosePressed(InputAction.CallbackContext _)
    {
        if (panel.activeSelf && brush.CancelShape()) return;
        SetOpen(false);
    }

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

    public void ChangeSize(float direction)
    {
        brush.StepSize(direction < 0f ? -1 : 1);
        Refresh();
    }

    public void SetTool(int tool)
    {
        brush.SetTool((WallTool)tool);
        Refresh();
    }

    public void ToggleFill()
    {
        brush.Filled = !brush.Filled;
        Refresh();
    }

    public void ToggleSnap()
    {
        brush.SnapToGrid = !brush.SnapToGrid;
        Refresh();
    }

    public void FinishShape() => brush.FinishShape();

    public void UndoPaint() => brush.Undo();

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
        paintLabel.text = brush.Paint == CellPaint.Wall ? "Parede" : "Borracha";
        sizeLabel.text = SizeText();
        clearLabel.text = confirmUntil < 0f ? "Limpar paredes" : "Confirmar?";
        fillLabel.text = brush.Filled ? "Cheio" : "Só borda";
        snapLabel.text = brush.SnapToGrid ? "Encaixar na grade: Sim" : "Encaixar na grade: Não";
        hintLabel.text = Hint(brush.Tool);
        fillButton.SetActive(brush.CanFill);
        sizeRow.SetActive(brush.UsesSize);
        finishButton.SetActive(brush.DrawsByPoints);
        for (int i = 0; i < toolButtons.Length; i++)
            toolButtons[i].color = i == (int)brush.Tool ? toolSelected : toolNormal;
    }

    string SizeText()
    {
        if (brush.Tool == WallTool.Free) return $"Tamanho: {brush.SizeMeters:0.#} m";
        return brush.WidthMeters <= 0f ? "Espessura: fina" : $"Espessura: {brush.WidthMeters:0.#} m";
    }

    static string Hint(WallTool tool)
    {
        switch (tool)
        {
            case WallTool.Rectangle: return "Retângulo: arraste de um canto ao outro. Câmera: botão do meio ou dois dedos.";
            case WallTool.Circle: return "Círculo: arraste do centro até a borda. Câmera: botão do meio ou dois dedos.";
            case WallTool.Polygon: return "Polígono: toque ponto a ponto e feche no primeiro ponto. Esc cancela.";
            case WallTool.Line: return "Linha: toque ponto a ponto; toque duas vezes no último para terminar. Esc cancela.";
            default: return "Livre: arraste no mapa para pintar. Câmera: botão do meio ou dois dedos.";
        }
    }
}
