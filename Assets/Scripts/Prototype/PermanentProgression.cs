using System;
using System.Collections.Generic;
using System.IO;

namespace MallowSpellpack
{
    public sealed class PermanentProgression
    {
        public static readonly UpgradeStat[] Purchasable =
        {
            UpgradeStat.Strength, UpgradeStat.Dexterity, UpgradeStat.Intelligence,
            UpgradeStat.Endurance, UpgradeStat.Affection, UpgradeStat.Wisdom, UpgradeStat.Mastery,
            UpgradeStat.Persistence, UpgradeStat.Bond, UpgradeStat.Resonance
        };
        public int Version { get; private set; }
        private readonly Dictionary<UpgradeStat, UpgradeDefinitionDto> definitions = new Dictionary<UpgradeStat, UpgradeDefinitionDto>();
        private readonly Dictionary<UpgradeStat, int> levels = new Dictionary<UpgradeStat, int>();
        private readonly Dictionary<UpgradeStat, long> spent = new Dictionary<UpgradeStat, long>();

        public event Action Changed;

        public PermanentProgression(UpgradeDefinitionDto[] source)
        {
            foreach (UpgradeDefinitionDto definition in source)
            {
                definitions.Add(definition.Stat, definition);
                levels.Add(definition.Stat, 0);
                spent.Add(definition.Stat, 0);
            }
        }

        public UpgradeDefinitionDto Definition(UpgradeStat stat) => definitions[stat];
        public int Level(UpgradeStat stat) => levels[stat];
        public long Cost(UpgradeStat stat) => definitions[stat].BaseCost + (long)definitions[stat].CostIncrement * levels[stat];
        public int Bonus(UpgradeStat stat) => (int)Math.Min(int.MaxValue, (long)definitions[stat].Increase * levels[stat]);

        public bool CanBuy(UpgradeStat stat, int gold)
        {
            if (gold < 0 || stat < UpgradeStat.Strength || !definitions.TryGetValue(stat, out UpgradeDefinitionDto definition))
                return false;
            long cost = Cost(stat);
            return levels[stat] < int.MaxValue && (definition.MaximumLevel == 0 || levels[stat] < definition.MaximumLevel)
                && cost > 0 && cost <= gold && cost <= int.MaxValue;
        }

        public bool TryBuy(UpgradeStat stat, int gold, out int cost)
        {
            cost = 0;
            if (!CanBuy(stat, gold))
            {
                return false;
            }

            long required = Cost(stat);
            if (spent[stat] > long.MaxValue - required) return false;
            cost = (int)required;
            spent[stat] += cost;
            levels[stat]++;
            Version++;
            return true;
        }

        public CharacterStatsDto BonusStats => new CharacterStatsDto
        {
            Attack = Bonus(UpgradeStat.Attack),
            MaxHealth = Bonus(UpgradeStat.MaxHealth),
            Defense = Bonus(UpgradeStat.Defense)
        };

        public CharacterStatsDto Apply(CharacterStatsDto stats, UpgradeStat preview = UpgradeStat.Attack)
        {
            foreach (UpgradeStat stat in Purchasable)
            {
                UpgradeDefinitionDto definition = definitions[stat];
                int level = levels[stat];
                bool canPreview = preview == stat && level < int.MaxValue
                    && (definition.MaximumLevel == 0 || level < definition.MaximumLevel);
                AttributeStats.Apply(ref stats, definition, level + (canPreview ? 1 : 0));
            }
            stats.PhysicalMinimum = Math.Min(stats.PhysicalMinimum, stats.PhysicalMaximum);
            stats.MagicalMinimum = Math.Min(stats.MagicalMinimum, stats.MagicalMaximum);
            return AttributeStats.Normalize(stats);
        }

        public UpgradeStateDto[] Capture()
        {
            var result = new UpgradeStateDto[levels.Count];
            int index = 0;
            foreach (var pair in levels)
            {
                result[index++] = new UpgradeStateDto { Stat = pair.Key, Level = pair.Value, SpentGold = spent[pair.Key] };
            }

            return result;
        }

        public void Restore(UpgradeStateDto[] saved, int schemaVersion = PlayerSaveDto.CurrentSchemaVersion)
        {
            int expected = schemaVersion < 7 ? 3 : schemaVersion < 8 ? 8 : levels.Count;
            if (saved == null || saved.Length != expected)
            {
                throw new InvalidDataException("영구 강화 저장 항목이 누락됐습니다.");
            }

            var seen = new HashSet<UpgradeStat>();
            foreach (UpgradeStateDto entry in saved)
            {
                if (entry == null || !definitions.ContainsKey(entry.Stat) || !seen.Add(entry.Stat) || entry.Level < 0
                    || (schemaVersion < 7 && entry.Stat > UpgradeStat.Defense)
                    || (schemaVersion == 7 && entry.Stat > UpgradeStat.Affection)
                    || (schemaVersion >= 10 && (entry.SpentGold < 0 || (entry.Level == 0 && entry.SpentGold != 0) || (entry.Level > 0 && entry.SpentGold == 0))))
                {
                    throw new InvalidDataException("영구 강화 저장 ID/단계가 올바르지 않습니다.");
                }

            }
            // Validate the entire payload before mutating levels. Legacy investments retain their IDs and bonuses.
            var restoredSpent = new Dictionary<UpgradeStat, long>();
            foreach (UpgradeStateDto entry in saved)
                restoredSpent[entry.Stat] = schemaVersion >= 10 ? entry.SpentGold : LegacyInvestment(entry.Stat, entry.Level);
            foreach (UpgradeStat stat in definitions.Keys) { levels[stat] = 0; spent[stat] = 0; }
            foreach (UpgradeStateDto entry in saved) { levels[entry.Stat] = entry.Level; spent[entry.Stat] = restoredSpent[entry.Stat]; }
            Version++;
        }

        public void Publish() => Changed?.Invoke();

        private static long LegacyInvestment(UpgradeStat stat, int level)
        {
            // Historical shipped prices, independent of later balance edits.
            long first = stat == UpgradeStat.Affection ? 500 : stat == UpgradeStat.Defense ? 30 : 20;
            long step = stat == UpgradeStat.Affection ? 500 : stat == UpgradeStat.Defense ? 15 : 10;
            try { return checked(first * level + checked((long)level * (level - 1) / 2 * step)); }
            catch (OverflowException) { throw new InvalidDataException("영구 강화 이전 투자 금액이 범위를 벗어났습니다."); }
        }

        public long Refund
        {
            get
            {
                long total = 0;
                foreach (long amount in spent.Values)
                {
                    if (total > long.MaxValue - amount) return long.MaxValue;
                    total += amount;
                }
                return total;
            }
        }

        public void Reset()
        {
            foreach (UpgradeStat stat in definitions.Keys) { levels[stat] = 0; spent[stat] = 0; }
            Version++;
        }
    }
}
