using TMPro;
using UnityEngine;

public class SheetAttributeItem : MonoBehaviour
{
    [SerializeField] TMP_Text valueText;
    [SerializeField] TMP_Text nameText;

    public void Show(SheetAttribute attribute)
    {
        valueText.SetText(attribute.Value);
        nameText.SetText(attribute.Name);
    }
}
