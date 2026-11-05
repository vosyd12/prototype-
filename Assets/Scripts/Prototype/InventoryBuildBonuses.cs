using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    public sealed partial class EquipmentInventory
    {
        private readonly Dictionary<int, float> supportAmplifiers = new Dictionary<int, float>();
        private readonly Dictionary<int, float> petBonuses = new Dictionary<int, float>();
        private readonly HashSet<int> adjacentItems = new HashSet<int>();
        private CharacterStatsDto cachedBuildStats;
        private float cachedMagicSkillBonus, cachedCooldownReduction;

        public float MagicSkillMultiplier { get { Rebuild(); return 1 + cachedMagicSkillBonus; } }
        public float CooldownMultiplier { get { Rebuild(); return 1 - Mathf.Min(.3f, cachedCooldownReduction); } }
        public float PetPlacementMultiplier(int id)
        {
            Rebuild();
            return 1 + (petBonuses.TryGetValue(id, out float value) ? value : 0);
        }

        // Read only the perimeter; multi-cell targets count once, and locked cells are never neighbors.
        private void CollectAdjacentItems(EquipmentItem item, Vector2Int position, int movedId = 0, Vector2Int movedPosition = default)
        {
            adjacentItems.Clear();
            for (int x = position.x; x < position.x + item.Definition.Width; x++)
            {
                AddAdjacent(x, position.y - 1, movedId, movedPosition);
                AddAdjacent(x, position.y + item.Definition.Height, movedId, movedPosition);
            }
            for (int y = position.y; y < position.y + item.Definition.Height; y++)
            {
                AddAdjacent(position.x - 1, y, movedId, movedPosition);
                AddAdjacent(position.x + item.Definition.Width, y, movedId, movedPosition);
            }
        }

        private void AddAdjacent(int x, int y, int movedId, Vector2Int movedPosition)
        {
            if (!IsUnlocked(x, y)) return;
            int id = VirtualCell(x, y, movedId, movedPosition);
            if (id != 0) adjacentItems.Add(id);
        }

        public void CopyAdjacentEffectTargets(EquipmentItem source, Vector2Int position, List<int> result,
            int movedId = 0, Vector2Int movedPosition = default)
        {
            result.Clear();
            EquipmentEffect effect = source.Definition.Effect;
            if (effect != EquipmentEffect.PetDamageAdjacent && effect != EquipmentEffect.AmplifySupportAdjacent) return;
            CollectAdjacentItems(source, position, movedId, movedPosition);
            foreach (int id in adjacentItems)
            {
                EquipmentDefinition target = owned[id].Definition;
                if (id == source.Id) continue;
                if (effect == EquipmentEffect.PetDamageAdjacent ? target.Kind == EquipmentKind.Pet
                    : target.Kind == EquipmentKind.Support && target.Effect != EquipmentEffect.AmplifySupportAdjacent)
                    result.Add(id);
            }
        }

        private float SupportMultiplier(int id)
            => 1 + (supportAmplifiers.TryGetValue(id, out float value) ? value : 0);

        private static int ScaledStat(int value, float multiplier)
            => AttributeStats.Clamp(Math.Floor(value * (double)multiplier + .000001));

        private void RebuildBuildBonuses()
        {
            supportAmplifiers.Clear();
            petBonuses.Clear();
            cachedBuildStats = default;
            cachedMagicSkillBonus = cachedCooldownReduction = 0;
            // Crystals cannot amplify other crystals: one pass, no feedback or recursive chains.
            foreach (var placement in placements)
            {
                EquipmentItem item = owned[placement.Key];
                if (item.Definition.Effect != EquipmentEffect.AmplifySupportAdjacent) continue;
                CollectAdjacentItems(item, placement.Value);
                foreach (int id in adjacentItems)
                {
                    EquipmentDefinition target = owned[id].Definition;
                    if (target.Kind != EquipmentKind.Support || target.Effect == EquipmentEffect.AmplifySupportAdjacent) continue;
                    supportAmplifiers.TryGetValue(id, out float value);
                    supportAmplifiers[id] = value + item.Definition.EffectValue;
                }
            }
            UpgradeDefinitionDto strength = null;
            foreach (UpgradeDefinitionDto growth in GameData.Current.Upgrades)
                if (growth.Stat == UpgradeStat.Strength) { strength = growth; break; }
            foreach (var placement in placements)
            {
                EquipmentItem item = owned[placement.Key];
                EquipmentDefinition definition = item.Definition;
                if (definition.Kind == EquipmentKind.Pet || definition.Kind == EquipmentKind.Stone || definition.Kind == EquipmentKind.Food) continue;
                float multiplier = SupportMultiplier(item.Id);
                if (strength != null) AttributeStats.Apply(ref cachedBuildStats, strength, ScaledStat(definition.Strength, multiplier));
                int minimumAttack = ScaledStat(definition.MinimumAttack, multiplier);
                cachedBuildStats.PhysicalMinimum = AttributeStats.Add(cachedBuildStats.PhysicalMinimum, minimumAttack);
                cachedBuildStats.MagicalMinimum = AttributeStats.Add(cachedBuildStats.MagicalMinimum, minimumAttack);
                cachedBuildStats.CriticalChance = AttributeStats.Add(cachedBuildStats.CriticalChance, ScaledStat(definition.CriticalChance, multiplier));
                cachedBuildStats.CriticalDamage = AttributeStats.Add(cachedBuildStats.CriticalDamage, ScaledStat(definition.CriticalDamage, multiplier));
                cachedBuildStats.DurationPercent = AttributeStats.Add(cachedBuildStats.DurationPercent, ScaledStat(definition.DurationPercent, multiplier));
                cachedBuildStats.PetDamagePercent = AttributeStats.Add(cachedBuildStats.PetDamagePercent, ScaledStat(definition.PetDamagePercent, multiplier));
                cachedBuildStats.MagicalDefense = AttributeStats.Add(cachedBuildStats.MagicalDefense, ScaledStat(definition.MagicalDefense, multiplier));
                float effect = definition.EffectValue * multiplier;
                if (definition.Effect == EquipmentEffect.MagicSkillDamage) cachedMagicSkillBonus += effect;
                else if (definition.Effect == EquipmentEffect.CooldownReduction) cachedCooldownReduction += effect;
                else if (definition.Effect == EquipmentEffect.PetDamageAdjacent)
                {
                    CollectAdjacentItems(item, placement.Value);
                    foreach (int id in adjacentItems)
                    {
                        if (owned[id].Definition.Kind != EquipmentKind.Pet) continue;
                        petBonuses.TryGetValue(id, out float value);
                        petBonuses[id] = value + effect;
                    }
                }
            }
        }

        public void ApplyBuildStats(ref CharacterStatsDto stats)
        {
            Rebuild();
            stats.PhysicalMinimum = AttributeStats.Add(stats.PhysicalMinimum, cachedBuildStats.PhysicalMinimum);
            stats.PhysicalMaximum = AttributeStats.Add(stats.PhysicalMaximum, cachedBuildStats.PhysicalMaximum);
            stats.MagicalMinimum = AttributeStats.Add(stats.MagicalMinimum, cachedBuildStats.MagicalMinimum);
            stats.MagicalMaximum = AttributeStats.Add(stats.MagicalMaximum, cachedBuildStats.MagicalMaximum);
            stats.MaxHealth = AttributeStats.Add(stats.MaxHealth, cachedBuildStats.MaxHealth);
            stats.PhysicalDefense = AttributeStats.Add(stats.PhysicalDefense, cachedBuildStats.PhysicalDefense);
            stats.MagicalDefense = AttributeStats.Add(stats.MagicalDefense, cachedBuildStats.MagicalDefense);
            stats.CriticalChance = AttributeStats.Add(stats.CriticalChance, cachedBuildStats.CriticalChance);
            stats.CriticalDamage = AttributeStats.Add(stats.CriticalDamage, cachedBuildStats.CriticalDamage);
            stats.DurationPercent = AttributeStats.Add(stats.DurationPercent, cachedBuildStats.DurationPercent);
            stats.PetDamagePercent = AttributeStats.Add(stats.PetDamagePercent, cachedBuildStats.PetDamagePercent);
            stats.PhysicalMinimum = Math.Min(stats.PhysicalMinimum, stats.PhysicalMaximum);
            stats.MagicalMinimum = Math.Min(stats.MagicalMinimum, stats.MagicalMaximum);
        }
    }
}
