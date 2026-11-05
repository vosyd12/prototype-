using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MallowSpellpack
{
    // 효과를 받는 실제 칸을 강조한다. 미리보기는 실제 모델을 바꾸지 않는다.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class InventorySynergyGraphic : MaskableGraphic
    {
        private EquipmentInventory inventory;
        private int version = -1, selected, moved, feedTarget;
        private float cellSize;
        private Vector2Int preview, origin;
        private readonly UIVertex[] quad = new UIVertex[4];
        private readonly List<EquipmentItem> sources = new List<EquipmentItem>(81);
        private readonly List<int> adjacentTargets = new List<int>(16);
        private static readonly Color Connected = new Color(.04f, .42f, .63f, .85f);
        private static readonly Color Empty = new Color(.10f, .57f, .30f, .9f);
        private static readonly Vector2Int[] Directions = { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };

        public void Show(EquipmentInventory model, float size, int selection, int moving = 0,
            Vector2Int position = default, int feeding = 0, Vector2Int boardOrigin = default)
        {
            if (inventory == model && version == model.Version && cellSize == size && selected == selection
                && moved == moving && preview == position && feedTarget == feeding && origin == boardOrigin)
                return;
            inventory = model;
            version = model.Version;
            cellSize = size;
            selected = selection;
            moved = moving;
            preview = position;
            feedTarget = feeding;
            origin = boardOrigin;
            inventory.CopyPlacedItems(sources);
            if (moved != 0 && !inventory.IsPlaced(moved))
            {
                EquipmentItem item = inventory.Find(moved);
                if (item != null)
                    sources.Add(item);
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (inventory == null)
                return;
            foreach (EquipmentItem item in sources)
            {
                Vector2Int position;
                if (item.Id == moved)
                    position = preview;
                else if (!inventory.Position(item.Id, out position))
                    continue;
                int target = inventory.EffectTarget(item.Id, position, moved, preview);
                inventory.CopyAdjacentEffectTargets(item, position, adjacentTargets, moved, preview);
                foreach (int id in adjacentTargets)
                {
                    Vector2Int neighborPosition;
                    if (id == moved) neighborPosition = preview;
                    else if (!inventory.Position(id, out neighborPosition)) continue;
                    EquipmentItem neighbor = inventory.Find(id);
                    Color tint = Connected;
                    if (selected != 0 && selected != item.Id && selected != id && moved == 0) tint.a = .25f;
                    Border(mesh, neighborPosition, neighbor.Definition.Width, neighbor.Definition.Height, tint);
                }
                if (target != 0)
                {
                    Vector2Int targetPosition;
                    if (target == moved)
                        targetPosition = preview;
                    else if (!inventory.Position(target, out targetPosition))
                        continue;
                    EquipmentItem recipient = inventory.Find(target);
                    Color tint = Connected;
                    if (selected != 0 && selected != item.Id && selected != target && moved == 0)
                        tint.a = .25f;
                    Border(mesh, targetPosition, recipient.Definition.Width, recipient.Definition.Height, tint);
                }
                if (item.Definition.Effect == EquipmentEffect.EmptyNeighborDefense
                    && (item.Id == selected || item.Id == moved))
                {
                    foreach (Vector2Int direction in Directions)
                    {
                        Vector2Int neighbor = position + direction;
                        if (!inventory.IsUnlocked(neighbor.x, neighbor.y))
                            continue;
                        int occupant = inventory.VirtualCell(neighbor.x, neighbor.y, moved, preview);
                        if (occupant == 0)
                            Border(mesh, neighbor, 1, 1, Empty);
                    }
                }
            }
            foreach (EquipmentItem item in sources)
                if (inventory.CanFeedPet(moved, item.Id) && inventory.Position(item.Id, out Vector2Int eligible))
                    Border(mesh, eligible, item.Definition.Width, item.Definition.Height, Empty);
            if (feedTarget != 0 && inventory.Position(feedTarget, out Vector2Int petPosition))
            {
                EquipmentItem pet = inventory.Find(feedTarget);
                Border(mesh, petPosition, pet.Definition.Width, pet.Definition.Height, Empty);
            }
        }

        private void Border(VertexHelper mesh, Vector2Int position, int width, int height, Color tint)
        {
            position -= origin;
            Vector2 a = new Vector2(position.x * cellSize + 4, -position.y * cellSize - 4);
            Vector2 b = a + new Vector2(width * cellSize - 8, -height * cellSize + 8);
            Line(mesh, a, new Vector2(b.x, a.y), 3, tint);
            Line(mesh, new Vector2(b.x, a.y), b, 3, tint);
            Line(mesh, b, new Vector2(a.x, b.y), 3, tint);
            Line(mesh, new Vector2(a.x, b.y), a, 3, tint);
        }

        private void Line(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 offset = new Vector2(-(b - a).y, (b - a).x).normalized * width * .5f;
            for (int i = 0; i < 4; i++)
            {
                quad[i] = UIVertex.simpleVert;
                quad[i].color = tint;
            }
            quad[0].position = a - offset;
            quad[1].position = a + offset;
            quad[2].position = b + offset;
            quad[3].position = b - offset;
            mesh.AddUIVertexQuad(quad);
        }
    }
}
