using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CombatBar : MonoBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] InitiativeSync initiative;
    [SerializeField] TMP_Text statusText;
    [SerializeField] TMP_Text toggleLabel;
    [SerializeField] Button newRoundButton;
    [SerializeField] Button undoButton;
    [SerializeField] float confirmSeconds = 3f;

    float confirmUntil = -1f;

    bool HasOrder => initiative.Shown.Entries.Length > 0;

    void OnEnable()
    {
        tokens.CombatChanged += Refresh;
        initiative.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        tokens.CombatChanged -= Refresh;
        initiative.Changed -= Refresh;
        confirmUntil = -1f;
    }

    void Start() => gameObject.SetActive(false);

    void Update()
    {
        if (confirmUntil < 0f || Time.unscaledTime <= confirmUntil) return;
        confirmUntil = -1f;
        Refresh();
    }

    public void ToggleCombat()
    {
        if (tokens.CombatActive && HasOrder && confirmUntil < 0f)
        {
            confirmUntil = Time.unscaledTime + confirmSeconds;
            Refresh();
            return;
        }

        confirmUntil = -1f;
        tokens.SetCombat(!tokens.CombatActive);
    }

    public void NewRound() => tokens.NewRound();

    public void UndoMove() => tokens.UndoLastMove();

    void Refresh()
    {
        statusText.gameObject.SetActive(tokens.CombatActive);
        statusText.SetText("Combate · Rodada {0}", tokens.Round);
        toggleLabel.text = !tokens.CombatActive ? "Iniciar combate"
            : confirmUntil < 0f ? "Encerrar combate" : "Confirmar?";
        newRoundButton.interactable = tokens.CombatActive && !HasOrder;
        undoButton.gameObject.SetActive(tokens.CombatActive);
    }
}
