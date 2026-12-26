using TMPro;
using UnityEngine;

public class SaveNotice : MonoBehaviour
{
    [SerializeField] TableSaveService saves;
    [SerializeField] SheetService sheets;
    [SerializeField] TMP_Text label;
    [SerializeField] float duration = 3f;

    float hideTime;

    void OnEnable()
    {
        saves.Notice += Show;
        sheets.Notice += Show;
    }

    void OnDisable()
    {
        saves.Notice -= Show;
        sheets.Notice -= Show;
    }

    void Start() => label.gameObject.SetActive(false);

    void Update()
    {
        if (label.gameObject.activeSelf && Time.unscaledTime >= hideTime)
            label.gameObject.SetActive(false);
    }

    void Show(string message)
    {
        label.SetText(message);
        label.gameObject.SetActive(true);
        hideTime = Time.unscaledTime + duration;
    }
}
