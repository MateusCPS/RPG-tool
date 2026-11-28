using UnityEngine;
using UnityEngine.EventSystems;
public class PanelDragHandle : MonoBehaviour, IDragHandler, IEndDragHandler
{
    [SerializeField] PanelWindow window;

    public void OnDrag(PointerEventData eventData) => window.Move(eventData.delta);

    public void OnEndDrag(PointerEventData eventData) => window.Save();
}
