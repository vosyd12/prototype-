using System;
using UnityEngine;

namespace MallowSpellpack
{
    public enum DamageType { Physical, Magical }

    public struct AttackSnapshot
    {
        public int Minimum, Maximum, CriticalChance, CriticalDamage;

        public static AttackSnapshot Capture(CharacterStatsDto stats, DamageType type)
        {
            return new AttackSnapshot
            {
                Minimum = type == DamageType.Physical ? stats.PhysicalMinimum : stats.MagicalMinimum,
                Maximum = type == DamageType.Physical ? stats.PhysicalMaximum : stats.MagicalMaximum,
                CriticalChance = stats.CriticalChance,
                CriticalDamage = stats.CriticalDamage
            };
        }

        public int Damage(float power, Element element, ElementValues bonus, ElementValues resistance)
        {
            // Random.Range(int, int) cannot represent int.MaxValue + 1.
            long width = (long)Maximum - Minimum + 1;
            int rolled = AttributeStats.Clamp(Minimum + Math.Min(width - 1, (long)(UnityEngine.Random.value * width)));
            double critical = UnityEngine.Random.Range(0, 100) < CriticalChance ? CriticalDamage / 100d : 1d;
            double damage = rolled * (double)power * Math.Max(0, 1 + bonus.Get(element))
                * (1 - Mathf.Clamp(resistance.Get(element), -1, .9f)) * critical;
            return rolled <= 0 || power <= 0 ? 0 : AttributeStats.Clamp(Math.Max(1, Math.Floor(damage)));
        }
    }

    public static class AttributeStats
    {
        public static int Clamp(long value) => (int)Math.Max(0, Math.Min(int.MaxValue, value));
        public static int Clamp(double value) => (int)Math.Max(0, Math.Min(int.MaxValue, value));
        public static int Add(int value, long bonus) => Clamp((long)value + bonus);

        public static CharacterStatsDto Normalize(CharacterStatsDto stats)
        {
            stats.PhysicalMinimum = Math.Max(0, stats.PhysicalMinimum);
            stats.PhysicalMaximum = Math.Max(stats.PhysicalMinimum, stats.PhysicalMaximum);
            stats.MagicalMinimum = Math.Max(0, stats.MagicalMinimum);
            stats.MagicalMaximum = Math.Max(stats.MagicalMinimum, stats.MagicalMaximum);
            stats.MaxHealth = Math.Max(1, stats.MaxHealth);
            stats.PhysicalDefense = Math.Max(0, stats.PhysicalDefense);
            stats.MagicalDefense = Math.Max(0, stats.MagicalDefense);
            stats.AttackSpeedPercent = Math.Max(0, stats.AttackSpeedPercent);
            stats.CriticalChance = Math.Max(0, Math.Min(100, stats.CriticalChance));
            stats.CriticalDamage = Math.Max(100, stats.CriticalDamage);
            stats.PetCapacity = Math.Max(1, stats.PetCapacity);
            stats.Attack = stats.MagicalMaximum;
            stats.Defense = stats.PhysicalDefense;
            return stats;
        }

        public static void Apply(ref CharacterStatsDto stats, UpgradeDefinitionDto growth, int level)
        {
            stats.PhysicalMinimum = Add(stats.PhysicalMinimum, (long)growth.PhysicalMinimumIncrease * level);
            stats.PhysicalMaximum = Add(stats.PhysicalMaximum, (long)growth.PhysicalMaximumIncrease * level);
            stats.MagicalMinimum = Add(stats.MagicalMinimum, (long)growth.MagicalMinimumIncrease * level);
            stats.MagicalMaximum = Add(stats.MagicalMaximum, (long)growth.MagicalMaximumIncrease * level);
            stats.MaxHealth = Add(stats.MaxHealth, (long)growth.HealthIncrease * level);
            stats.PhysicalDefense = Add(stats.PhysicalDefense, (long)growth.PhysicalDefenseIncrease * level);
            stats.MagicalDefense = Add(stats.MagicalDefense, (long)growth.MagicalDefenseIncrease * level);
            stats.AttackSpeedPercent = Add(stats.AttackSpeedPercent, (long)growth.AttackSpeedIncrease * level);
            stats.CriticalChance = Add(stats.CriticalChance, (long)growth.CriticalChanceIncrease * level);
            stats.FlatDamageReduction = (int)Math.Max(int.MinValue, Math.Min(int.MaxValue,
                (long)stats.FlatDamageReduction + (long)growth.FlatReductionIncrease * (level / Math.Max(1, growth.FlatReductionEveryLevels))));
            stats.PetCapacity = Add(stats.PetCapacity, (long)growth.PetCapacityIncrease * level);
            stats.DurationPercent = Add(stats.DurationPercent, (long)growth.DurationIncrease * level);
            stats.PetDamagePercent = Add(stats.PetDamagePercent, (long)growth.PetDamageIncrease * level);
            stats.SynergyPercent = Add(stats.SynergyPercent, (long)growth.SynergyIncrease * level);
        }

        public static int IncomingDamage(int attack, int defense, int flatReduction)
        {
            if (attack <= 0) return 0;
            double reduced = attack * (100d / (100d + Math.Max(0, defense))) - flatReduction;
            return Clamp(Math.Max(1, Math.Floor(reduced)));
        }

        public static bool Different(CharacterStatsDto a, CharacterStatsDto b)
            => a.PhysicalMinimum != b.PhysicalMinimum || a.PhysicalMaximum != b.PhysicalMaximum
                || a.MagicalMinimum != b.MagicalMinimum || a.MagicalMaximum != b.MagicalMaximum
                || a.MaxHealth != b.MaxHealth || a.PhysicalDefense != b.PhysicalDefense
                || a.MagicalDefense != b.MagicalDefense || a.AttackSpeedPercent != b.AttackSpeedPercent
                || a.CriticalChance != b.CriticalChance || a.FlatDamageReduction != b.FlatDamageReduction
                || a.CriticalDamage != b.CriticalDamage
                || a.PetCapacity != b.PetCapacity || a.DurationPercent != b.DurationPercent
                || a.PetDamagePercent != b.PetDamagePercent || a.SynergyPercent != b.SynergyPercent;
    }

    public enum CandidateStat { MinimumAttack, DurationPercent, PetDamagePercent, SynergyPercent }

    [Serializable]
    public sealed class CandidateStatDefinitionDto
    {
        public CandidateStat Id;
        public string Name;
        public int Minimum;
        public int Maximum;
    }

    [Serializable]
    public struct CandidateStatValues
    {
        public int MinimumAttack, DurationPercent, PetDamagePercent, SynergyPercent;

        public bool TryAdd(CandidateStatDefinitionDto definition, int amount)
        {
            if (definition == null || !Enum.IsDefined(typeof(CandidateStat), definition.Id)) return false;
            int current;
            switch (definition.Id)
            {
                case CandidateStat.MinimumAttack: current = MinimumAttack; break;
                case CandidateStat.DurationPercent: current = DurationPercent; break;
                case CandidateStat.PetDamagePercent: current = PetDamagePercent; break;
                default: current = SynergyPercent; break;
            }
            long next = (long)current + amount;
            if (next < definition.Minimum || next > definition.Maximum) return false;
            switch (definition.Id)
            {
                case CandidateStat.MinimumAttack: MinimumAttack = (int)next; break;
                case CandidateStat.DurationPercent: DurationPercent = (int)next; break;
                case CandidateStat.PetDamagePercent: PetDamagePercent = (int)next; break;
                case CandidateStat.SynergyPercent: SynergyPercent = (int)next; break;
            }
            return true;
        }

        public CharacterStatsDto ApplyMinimumAttack(CharacterStatsDto stats)
        {
            stats.PhysicalMinimum = Math.Min(stats.PhysicalMaximum, AttributeStats.Add(stats.PhysicalMinimum, MinimumAttack));
            stats.MagicalMinimum = Math.Min(stats.MagicalMaximum, AttributeStats.Add(stats.MagicalMinimum, MinimumAttack));
            return stats;
        }

        public int PetDamage(int damage) => Scale(damage, PetDamagePercent);
        public int SynergyBonus(int bonus) => Scale(bonus, SynergyPercent);
        public float Duration(float seconds) => seconds * (float)Math.Max(0, 1 + DurationPercent / 100d);
        private static int Scale(int value, int percent) => AttributeStats.Clamp(Math.Floor(value * Math.Max(0, 1 + percent / 100d)));
    }
}
