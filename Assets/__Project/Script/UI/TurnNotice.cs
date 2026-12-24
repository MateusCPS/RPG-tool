using TMPro;
using UnityEngine;

public class TurnNotice : MonoBehaviour
{
    [SerializeField] InitiativeSync initiative;
    [SerializeField] GameObject panel;
    [SerializeField] TMP_Text label;
    [SerializeField] float duration = 4f;

    string shownTurn = "";
    float hideTime;

    void OnEnable() => initiative.Changed += OnChanged;
    void OnDisable() => initiative.Changed -= OnChanged;
    void Start() => panel.SetActive(false);

    void Update()
    {
        if (panel.activeSelf && Time.unscaledTime >= hideTime) panel.SetActive(false);
    }

    void OnChanged()
    {
        InitiativeState state = initiative.Shown;
        string turn = state.IsMyTurn ? $"{state.Round}/{state.TurnId}" : "";
        if (turn == shownTurn) return;

        shownTurn = turn;
        panel.SetActive(state.IsMyTurn);
        if (!state.IsMyTurn) return;

        label.SetText($"Sua vez: {state.Entries[state.Turn].Name}");
        hideTime = Time.unscaledTime + duration;
    }
}
