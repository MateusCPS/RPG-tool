using UnityEngine;
using UnityEngine.EventSystems;

public class PanelResizeHandle : MonoBehaviour, IDragHandler, IEndDragHandler
{
    [SerializeField] PanelWindow window;

    public void OnDrag(PointerEventData eventData) => window.Resize(eventData.delta);

    public void OnEndDrag(PointerEventData eventData) => window.Save();
}
