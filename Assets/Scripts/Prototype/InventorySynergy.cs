using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    public readonly struct InventorySynergy
    {
        public readonly int SourceId;
        public readonly int TargetId;
        public readonly float Value;
        public readonly bool Elemental;

        public InventorySynergy(int sourceId, int targetId, float value, bool elemental)
        {
            SourceId = sourceId;
            TargetId = targetId;
            Value = value;
            Elemental = elemental;
        }
    }

    public sealed partial class EquipmentInventory
    {
        private static readonly Vector2Int[] NeighborDirections =
        {
            Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down
        };
        private readonly List<InventorySynergy> synergies = new List<InventorySynergy>();
        private readonly Dictionary<int, float> weaponBonuses = new Dictionary<int, float>();
        private int activePetId;

        public IReadOnlyList<InventorySynergy> Synergies { get { Rebuild(); return synergies; } }
        public int ActivePetId { get { Rebuild(); return activePetId; } }
        public float AttackDamageMultiplier { get { Rebuild(); return 1 + ReadWeaponBonus(AttackSourceId); } }
        public float WeaponBonus(int id) { Rebuild(); return ReadWeaponBonus(id); }
        private float ReadWeaponBonus(int id) => weaponBonuses.TryGetValue(id, out float value) ? value : 0;

        public void CopyPlacedItems(List<EquipmentItem> result)
        {
            result.Clear();
            foreach (int id in placements.Keys)
                result.Add(owned[id]);
        }

        public int EffectTarget(int id, Vector2Int position, int movedId = 0, Vector2Int movedPosition = default)
        {
            EquipmentItem source = Find(id);
            if (source == null || (source.Definition.Kind != EquipmentKind.Stone
                && source.Definition.Effect != EquipmentEffect.WeaponDamageLeft))
                return 0;
            int target = VirtualCell(position.x - 1, position.y, movedId, movedPosition);
            EquipmentItem item = Find(target);
            if (item == null || target == id)
                return 0;
            bool valid = source.Definition.Kind == EquipmentKind.Stone
                ? item.Definition.Kind == EquipmentKind.Equipment || item.Definition.Kind == EquipmentKind.Staff
                : item.Definition.Kind == EquipmentKind.Staff;
            return valid ? target : 0;
        }

        public int EmptyNeighborCount(int id, Vector2Int position, int movedId = 0, Vector2Int movedPosition = default)
        {
            int count = 0;
            foreach (Vector2Int direction in NeighborDirections)
            {
                Vector2Int p = position + direction;
                if (!IsUnlocked(p.x, p.y))
                    continue;
                int occupant = VirtualCell(p.x, p.y, movedId, movedPosition);
                // 드래그 중인 원래 자리만 가상으로 비운다. 실제 격자는 바꾸지 않는다.
                if (occupant == 0 || occupant == id)
                    count++;
            }
            return count;
        }

        internal int VirtualCell(int x, int y, int movedId, Vector2Int movedPosition)
        {
            EquipmentItem moved = Find(movedId);
            if (moved != null && x >= movedPosition.x && y >= movedPosition.y
                && x < movedPosition.x + moved.Definition.Width && y < movedPosition.y + moved.Definition.Height)
                return movedId;
            int occupant = AtCell(x, y);
            return movedId != 0 && occupant == movedId ? 0 : occupant;
        }

        public bool CanFeedPet(int foodId, int petId)
        {
            EquipmentItem food = Find(foodId), companion = Find(petId);
            return food != null && companion != null && foodId != petId
                && food.Definition.Effect == EquipmentEffect.FeedPet
                && companion.Definition.Kind == EquipmentKind.Pet && IsPlaced(petId)
                && companion.PetAttackBonus <= int.MaxValue - (int)food.Definition.EffectValue;
        }

        public bool FeedPet(int foodId, int petId)
        {
            if (!CanFeedPet(foodId, petId))
                return false;
            EquipmentItem food = owned[foodId];
            owned[petId].PetAttackBonus += (int)food.Definition.EffectValue;
            ClearCells(foodId);
            placements.Remove(foodId);
            owned.Remove(foodId);
            items.Remove(food);
            Changed();
            return true;
        }

        public int PetAttack(int playerAttack, int petId = 0)
        {
            Rebuild();
            EquipmentItem companion = Find(petId == 0 ? activePetId : petId);
            if (companion == null)
                return 0;
            long basis = Math.Max(1, (long)Math.Ceiling(playerAttack * (double)companion.Definition.PetAttackScale));
            return AttributeStats.Clamp(Math.Floor((basis + companion.PetAttackBonus) * (double)PetPlacementMultiplier(companion.Id)));
        }

        private void RebuildSynergies()
        {
            synergies.Clear();
            weaponBonuses.Clear();
            activePetId = 0;
            foreach (var placement in placements)
            {
                EquipmentItem item = owned[placement.Key];
                if (item.Definition.Kind == EquipmentKind.Pet && (activePetId == 0 || item.Id < activePetId))
                    activePetId = item.Id;
                int target = EffectTarget(item.Id, placement.Value);
                if (target != 0)
                {
                    bool elemental = item.Definition.Kind == EquipmentKind.Stone;
                    float value = elemental ? item.elementalBonus : item.Definition.EffectValue * SupportMultiplier(item.Id);
                    synergies.Add(new InventorySynergy(item.Id, target, value, elemental));
                    if (!elemental)
                        weaponBonuses[target] = ReadWeaponBonus(target) + value;
                }
                if (item.Definition.Effect == EquipmentEffect.EmptyNeighborDefense)
                {
                    long bonus = (long)(EmptyNeighborCount(item.Id, placement.Value) * (double)item.Definition.EffectValue * SupportMultiplier(item.Id));
                    cachedDefense = (int)Math.Min(int.MaxValue, cachedDefense + bonus);
                }
            }
        }
    }
}
