using UnityEngine;

public class PanelLayoutReset : MonoBehaviour
{
    [SerializeField] PanelWindow[] windows;

    public void ResetAll()
    {
        foreach (PanelWindow window in windows)
            window.ResetLayout();
    }
}