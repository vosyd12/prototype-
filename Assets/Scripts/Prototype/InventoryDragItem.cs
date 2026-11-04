using UnityEngine;
using UnityEngine.EventSystems;

namespace MallowSpellpack
{
    public sealed class InventoryDragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        PrototypeHud hud;
        public int ItemId
        {
            get; private set;
        }
        bool placed;
        private bool dragStarted;
        public void Initialize(PrototypeHud owner, int id, bool onBoard)
        {
            hud = owner;
            ItemId = id;
            placed = onBoard;
        }
        public void OnPointerDown(PointerEventData eventData)
        {
            dragStarted = false;
            hud.HideInventoryTooltip();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hud.HoverInventoryItem(ItemId, (RectTransform)transform, eventData);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hud.LeaveInventoryItem((RectTransform)transform);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragStarted = true;
            hud.BeginItemDrag(ItemId, placed, (RectTransform)transform, eventData);
        }
        public void OnDrag(PointerEventData eventData) => hud.MoveItemDrag(eventData);
        public void OnEndDrag(PointerEventData eventData) => hud.EndItemDrag(eventData);
        public void OnPointerClick(PointerEventData eventData)
        {
            if (!dragStarted && !eventData.dragging && eventData.button == PointerEventData.InputButton.Left)
            {
                hud.SelectInventoryItem(ItemId);
                hud.ShowInventoryItemTooltip(ItemId, (RectTransform)transform);
            }
        }
    }
}
