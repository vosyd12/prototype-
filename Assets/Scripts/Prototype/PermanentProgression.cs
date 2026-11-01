using System;
using System.Collections.Generic;
using System.IO;

namespace MallowSpellpack
{
    public sealed class PermanentProgression
    {
        private readonly Dictionary<UpgradeStat, UpgradeDefinitionDto> definitions = new Dictionary<UpgradeStat, UpgradeDefinitionDto>();
        private readonly Dictionary<UpgradeStat, int> levels = new Dictionary<UpgradeStat, int>();

        public event Action Changed;

        public PermanentProgression(UpgradeDefinitionDto[] source)
        {
            foreach (UpgradeDefinitionDto definition in source)
            {
                definitions.Add(definition.Stat, definition);
                levels.Add(definition.Stat, 0);
            }
        }

        public UpgradeDefinitionDto Definition(UpgradeStat stat) => definitions[stat];
        public int Level(UpgradeStat stat) => levels[stat];
        public long Cost(UpgradeStat stat) => definitions[stat].BaseCost + (long)definitions[stat].CostIncrement * levels[stat];
        public int Bonus(UpgradeStat stat) => (int)Math.Min(int.MaxValue, (long)definitions[stat].Increase * levels[stat]);

        public bool CanBuy(UpgradeStat stat, int gold)
        {
            UpgradeDefinitionDto definition = definitions[stat];
            return levels[stat] < int.MaxValue && (definition.MaximumLevel == 0 || levels[stat] < definition.MaximumLevel)
                && Cost(stat) <= gold && Bonus(stat) < int.MaxValue;
        }

        public bool TryBuy(UpgradeStat stat, int gold, out int cost)
        {
            cost = 0;
            if (!CanBuy(stat, gold))
            {
                return false;
            }

            cost = (int)Cost(stat);
            levels[stat]++;
            return true;
        }

        public CharacterStatsDto BonusStats => new CharacterStatsDto
        {
            Attack = Bonus(UpgradeStat.Attack),
            MaxHealth = Bonus(UpgradeStat.MaxHealth),
            Defense = Bonus(UpgradeStat.Defense)
        };

        public UpgradeStateDto[] Capture()
        {
            var result = new UpgradeStateDto[levels.Count];
            int index = 0;
            foreach (var pair in levels)
            {
                result[index++] = new UpgradeStateDto { Stat = pair.Key, Level = pair.Value };
            }

            return result;
        }

        public void Restore(UpgradeStateDto[] saved)
        {
            if (saved == null || saved.Length != levels.Count)
            {
                throw new InvalidDataException("영구 강화 저장 항목이 누락됐습니다.");
            }

            var seen = new HashSet<UpgradeStat>();
            foreach (UpgradeStateDto entry in saved)
            {
                if (entry == null || !definitions.ContainsKey(entry.Stat) || !seen.Add(entry.Stat) || entry.Level < 0)
                {
                    throw new InvalidDataException("영구 강화 저장 ID/단계가 올바르지 않습니다.");
                }

                // 밸런스 패치로 새 상한이 낮아져도 이미 구매한 투자 단계는 삭제하지 않는다.
                levels[entry.Stat] = entry.Level;
            }
        }

        public void Publish() => Changed?.Invoke();
    }
}
