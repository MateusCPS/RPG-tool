using TMPro;
using UnityEngine;

public class SheetSectionItem : MonoBehaviour
{
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text bodyText;

    public void Show(SheetSection section)
    {
        titleText.SetText(section.Title);
        titleText.gameObject.SetActive(section.Title.Length > 0);
        bodyText.SetText(section.Text.Length > 0 ? section.Text : "Nada escrito ainda.");
    }
}
