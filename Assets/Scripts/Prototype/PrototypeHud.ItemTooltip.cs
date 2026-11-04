using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MallowSpellpack
{
    public sealed partial class PrototypeHud
    {
        private const float ItemHoverDelay = .35f;
        private const float TooltipMargin = 12f;
        private RectTransform itemTooltip, tooltipSource;
        private Text tooltipTitle, tooltipBody;
        private readonly Vector3[] tooltipCorners = new Vector3[4];
        private int tooltipItemId, tooltipInventoryVersion = -1, tooltipPermanentVersion = -1;
        private float tooltipShowTime;
        private int tooltipOpenedFrame = -1;
        private bool tooltipPinned;

        private void BuildInventoryTooltip()
        {
            Image surface = Panel("ItemTooltip", viewport, Vector2.one * .5f, Vector2.zero,
                new Vector2(300, 180), PrototypeUi.Surface);
            itemTooltip = surface.rectTransform;
            PrototypeUi.AddSurfaceBorder(surface, PrototypeUi.ButtonBorder);
            CanvasGroup group = surface.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            tooltipTitle = Label("Title", itemTooltip, "", new Vector2(0, 1),
                new Vector2(14, -12), new Vector2(272, 26), 17, TextAnchor.UpperLeft);
            tooltipTitle.rectTransform.pivot = new Vector2(0, 1);
            tooltipBody = Label("Effects", itemTooltip, "", new Vector2(0, 1),
                new Vector2(14, -44), new Vector2(272, 200), 14, TextAnchor.UpperLeft);
            tooltipBody.rectTransform.pivot = new Vector2(0, 1);
            tooltipBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            tooltipBody.verticalOverflow = VerticalWrapMode.Overflow;
            itemTooltip.gameObject.SetActive(false);
        }

        public void HoverInventoryItem(int id, RectTransform source, PointerEventData data)
        {
            bool touch = data is ExtendedPointerEventData extended
                ? extended.pointerType == UIPointerType.Touch : data.pointerId >= 0;
            if (touch || !InventoryOpen || dragging)
                return;
            HideInventoryTooltip();
            tooltipItemId = id;
            tooltipSource = source;
            tooltipShowTime = Time.unscaledTime + ItemHoverDelay;
        }

        public void LeaveInventoryItem(RectTransform source)
        {
            if (!tooltipPinned && tooltipSource == source)
                HideInventoryTooltip();
        }

        public void ShowInventoryItemTooltip(int id, RectTransform source)
        {
            if (!InventoryOpen || dragging || world.Inventory.Find(id) == null || source == null)
                return;
            HideInventoryTooltip();
            tooltipItemId = id;
            tooltipSource = source;
            tooltipPinned = true;
            tooltipOpenedFrame = Time.frameCount;
            tooltipShowTime = Time.unscaledTime;
            RefreshInventoryTooltip();
        }

        public void HideInventoryTooltip()
        {
            tooltipItemId = 0;
            tooltipSource = null;
            tooltipPinned = false;
            tooltipOpenedFrame = -1;
            tooltipInventoryVersion = tooltipPermanentVersion = -1;
            if (itemTooltip != null)
                itemTooltip.gameObject.SetActive(false);
        }

        private void UpdateInventoryTooltip()
        {
            if (tooltipItemId == 0)
                return;
            bool pressed = Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame
                || Mouse.current.rightButton.wasPressedThisFrame);
            pressed |= Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
            bool scrolled = Mouse.current != null && Mouse.current.scroll.ReadValue().sqrMagnitude > 0;
            if (!InventoryOpen || world.CardSelectionOpen || dragging || tooltipSource == null || !tooltipSource.gameObject.activeInHierarchy
                || world.Inventory.Find(tooltipItemId) == null
                || (pressed && tooltipOpenedFrame != Time.frameCount) || scrolled
                || boardScroll.velocity.sqrMagnitude > 1)
            {
                HideInventoryTooltip();
                return;
            }
            if (Time.unscaledTime >= tooltipShowTime)
                RefreshInventoryTooltip();
        }

        private void RefreshInventoryTooltip()
        {
            EquipmentItem item = world.Inventory.Find(tooltipItemId);
            if (item == null || tooltipSource == null)
                return;
            if (!itemTooltip.gameObject.activeSelf || tooltipInventoryVersion != world.Inventory.Version
                || tooltipPermanentVersion != world.Permanent.Version)
            {
                tooltipTitle.text = "<b>" + item.name + "</b>";
                tooltipBody.text = InventoryTooltipDescription(item);
                float width = Mathf.Min(300, viewport.rect.width - TooltipMargin * 2);
                tooltipTitle.rectTransform.sizeDelta = new Vector2(width - 28, 26);
                tooltipBody.rectTransform.sizeDelta = new Vector2(width - 28, 200);
                float height = tooltipBody.preferredHeight;
                tooltipBody.rectTransform.sizeDelta = new Vector2(width - 28, height);
                itemTooltip.sizeDelta = new Vector2(width, height + 58);
                tooltipInventoryVersion = world.Inventory.Version;
                tooltipPermanentVersion = world.Permanent.Version;
            }
            PositionInventoryTooltip();
            itemTooltip.SetAsLastSibling();
            itemTooltip.gameObject.SetActive(true);
        }

        private void PositionInventoryTooltip()
        {
            tooltipSource.GetWorldCorners(tooltipCorners);
            Vector2 minimum = viewport.InverseTransformPoint(tooltipCorners[0]);
            Vector2 maximum = viewport.InverseTransformPoint(tooltipCorners[2]);
            Rect target = UnityEngine.Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
            Rect bounds = viewport.rect;
            Vector2 size = itemTooltip.sizeDelta;
            Vector2 position = Vector2.zero;
            float bestOverlap = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                Vector2 candidate = i == 0 ? new Vector2(target.center.x, target.yMax + 10 + size.y * .5f)
                    : i == 1 ? new Vector2(target.center.x, target.yMin - 10 - size.y * .5f)
                    : i == 2 ? new Vector2(target.xMax + 10 + size.x * .5f, target.center.y)
                    : new Vector2(target.xMin - 10 - size.x * .5f, target.center.y);
                candidate.x = Mathf.Clamp(candidate.x, bounds.xMin + TooltipMargin + size.x * .5f,
                    bounds.xMax - TooltipMargin - size.x * .5f);
                candidate.y = Mathf.Clamp(candidate.y, bounds.yMin + TooltipMargin + size.y * .5f,
                    bounds.yMax - TooltipMargin - size.y * .5f);
                Rect box = new Rect(candidate - size * .5f, size);
                float overlap = Mathf.Max(0, Mathf.Min(box.xMax, target.xMax) - Mathf.Max(box.xMin, target.xMin))
                    * Mathf.Max(0, Mathf.Min(box.yMax, target.yMax) - Mathf.Max(box.yMin, target.yMin));
                if (overlap < bestOverlap)
                {
                    position = candidate;
                    bestOverlap = overlap;
                }
                if (overlap == 0)
                    break;
            }
            itemTooltip.anchoredPosition = position;
        }

        private string InventoryTooltipDescription(EquipmentItem item)
        {
            EquipmentDefinition definition = item.Definition;
            string effect;
            if (definition.Kind == EquipmentKind.Stone)
                effect = $"왼쪽 장비의 {ElementLabel(item.element)} 피해 +{item.elementalBonus * 100:0.#}%p";
            else if (definition.Effect == EquipmentEffect.WeaponDamageLeft)
                effect = $"왼쪽 지팡이의 기본 공격·스킬 피해 +{definition.EffectValue * 100:0.#}%";
            else if (definition.Effect == EquipmentEffect.EmptyNeighborDefense)
                effect = $"인접 빈칸마다 방어 +{definition.EffectValue:0.##}";
            else if (definition.Effect == EquipmentEffect.FeedPet)
                effect = $"펫 공격력 영구 +{definition.EffectValue:0.##}";
            else if (definition.Kind == EquipmentKind.Pet)
                return "<b>기본 효과</b>\n동행하며 도약 공격"
                    + $"\n\n<b>개별 성장</b>\n먹이 공격력 +{item.PetAttackBonus}";
            else
            {
                var effects = new List<string>();
                if (item.attack != 0)
                    effects.Add($"공격 {item.attack:+0;-0}");
                if (item.health != 0)
                    effects.Add($"HP {item.health:+0;-0}");
                if (item.defense != 0)
                    effects.Add($"방어 {item.defense:+0;-0}");
                if (item.elementalBonus != 0)
                    effects.Add($"{ElementLabel(item.element)} 피해 +{item.elementalBonus * 100:0.##}%p");
                effect = effects.Count == 0 ? "기본 능력치 없음" : string.Join("\n", effects);
            }
            return "<b>기본 효과</b>\n" + effect;
        }
    }
}
