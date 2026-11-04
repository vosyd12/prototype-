using System;

namespace MallowSpellpack
{
    public sealed class CharacterState
    {
        public CharacterStatsDto Stats
        {
            get; private set;
        }
        public int Health
        {
            get; private set;
        }

        public void SetStats(CharacterStatsDto stats)
        {
            Stats = AttributeStats.Normalize(stats);
            Health = Math.Min(Health, Stats.MaxHealth);
        }

        public void SetHealth(int health)
        {
            Health = Math.Max(0, Math.Min(health, Stats.MaxHealth));
        }

        public void RestoreHealth(int amount)
        {
            SetHealth((int)Math.Min(int.MaxValue, (long)Health + Math.Max(0, amount)));
        }
    }
}
