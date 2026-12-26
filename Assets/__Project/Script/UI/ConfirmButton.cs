using TMPro;
using UnityEngine;

public class ConfirmButton : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] string question = "Confirmar?";
    [SerializeField] float seconds = 3f;

    string normalText;
    float askedUntil = -1f;

    void Update()
    {
        if (askedUntil >= 0f && Time.unscaledTime > askedUntil) Cancel();
    }

    void OnDisable() => Cancel();

    public bool Click()
    {
        if (askedUntil >= 0f)
        {
            Cancel();
            return true;
        }

        normalText = label.text;
        label.SetText(question);
        askedUntil = Time.unscaledTime + seconds;
        return false;
    }

    public void Cancel()
    {
        if (askedUntil < 0f) return;
        askedUntil = -1f;
        label.SetText(normalText);
    }
}
