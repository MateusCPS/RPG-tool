using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ToolbarCollapse : MonoBehaviour
{
    const string HiddenKey = "toolbar.hidden";

    [SerializeField] GameObject items;
    [SerializeField] Image arrow;
    [SerializeField] Sprite hideIcon;
    [SerializeField] Sprite showIcon;

    InputAction toggleAction;

    void Awake() => toggleAction = new InputAction("Barra", binding: "<Keyboard>/h");

    void OnEnable()
    {
        toggleAction.performed += OnTogglePressed;
        toggleAction.Enable();
    }

    void OnDisable()
    {
        toggleAction.performed -= OnTogglePressed;
        toggleAction.Disable();
    }

    void OnDestroy() => toggleAction.Dispose();

    void Start() => Apply(PlayerPrefs.GetInt(HiddenKey, 0) == 1);

    public void Toggle()
    {
        bool hidden = items.activeSelf;
        PlayerPrefs.SetInt(HiddenKey, hidden ? 1 : 0);
        PlayerPrefs.Save();
        Apply(hidden);
    }

    void OnTogglePressed(InputAction.CallbackContext _)
    {
        if(IsTyping()) return;
        Toggle();
    }

    static bool IsTyping()
    {
        GameObject focused = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return focused != null && focused.GetComponent<TMP_InputField>() != null;
    }

    void Apply(bool hidden)
    {
        items.SetActive(!hidden);
        arrow.sprite = hidden ? showIcon : hideIcon;
    }
}
