using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Touch/mouse drag-and-drop handler for an inventory cell.</summary>
public class InventorySlotDragHandler : MonoBehaviour, IBeginDragHandler, IDropHandler, IEndDragHandler
{
    public InventoryUIController owner;
    public int slotIndex;
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (owner != null) owner.BeginDrag(slotIndex);
    }
    public void OnDrop(PointerEventData eventData)
    {
        if (owner != null) owner.DropOn(slotIndex);
    }
    public void OnEndDrag(PointerEventData eventData)
    {
        if (owner != null) owner.EndDrag();
    }
}
