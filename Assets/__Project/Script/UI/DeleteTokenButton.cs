using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class DeleteTokenButton : MonoBehaviour
{
    [SerializeField] TokenManager tokens;
    [SerializeField] float confirmSeconds = 3f;

    Button button;
    TMP_Text label;
    float confirmUntil = -1f;

    void Awake()
    {
        button = GetComponent<Button>();
        label = GetComponentInChildren<TMP_Text>(true);
        button.onClick.AddListener(Press);
    }

    void OnEnable()
    {
        tokens.SelectionChanged += Refresh;
        tokens.PermissionsChanged += Refresh;
        tokens.DeletePressed += Press;
        Refresh();
    }

    void OnDisable()
    {
        tokens.SelectionChanged -= Refresh;
        tokens.PermissionsChanged -= Refresh;
        tokens.DeletePressed -= Press;
    }

    void Update()
    {
        if (confirmUntil >= 0f && Time.unscaledTime > confirmUntil) Refresh();
    }

    void Press()
    {
        int count = tokens.SelectedTokenCount;
        if (!tokens.CanManageTokens || count == 0) return;

        if (count > 1 && confirmUntil < 0f)
        {
            confirmUntil = Time.unscaledTime + confirmSeconds;
            label.SetText($"Apagar os {count}? Confirme");
            return;
        }
        tokens.DeleteSelected();
    }

    void Refresh()
    {
        confirmUntil = -1f;
        int count = tokens.SelectedTokenCount;
        label.SetText(count > 1 ? $"Apagar {count} tokens" : "Apagar token");
        button.interactable = count > 0 && tokens.CanManageTokens;
    }
}