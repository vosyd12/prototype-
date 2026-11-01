using UnityEngine;
using UnityEngine.EventSystems;

namespace MallowSpellpack
{
    public sealed class InventoryDragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        PrototypeHud hud;
        public int ItemId
        {
            get; private set;
        }
        bool placed;
        public void Initialize(PrototypeHud owner, int id, bool onBoard)
        {
            hud = owner;
            ItemId = id;
            placed = onBoard;
        }
        public void OnBeginDrag(PointerEventData eventData) => hud.BeginItemDrag(ItemId, placed, (RectTransform)transform, eventData);
        public void OnDrag(PointerEventData eventData) => hud.MoveItemDrag(eventData);
        public void OnEndDrag(PointerEventData eventData) => hud.EndItemDrag(eventData);
        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging)
                hud.SelectInventoryItem(ItemId);
        }
    }
}
