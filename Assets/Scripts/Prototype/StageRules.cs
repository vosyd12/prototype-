using System;
using UnityEngine;

namespace MallowSpellpack
{
    public enum BattlePhase
    {
        Farming = 0, BossIntro = 1, BossBattle = 2, RetryFarming = 3
    }

    [Serializable]
    public sealed class StageRules
    {
        [Min(1), InspectorName("Boss Kills")] public int FirstBossKills = 30;
        [Min(0)] public int KillsPerStage = 1;
        // 기존 직렬화 필드를 보존한다. 사망 후에도 FirstBossKills를 공통 목표로 사용한다.
        [HideInInspector] public int RetryBossKills = 100;
        [Min(.1f)] public float BossIntroDuration = 1f;
        [Min(1)] public int EnemyAttack = 9;
        [Min(0)] public int EnemyGold = 3;
        // 이전 씬의 값을 보존하지만 현재 일반 슬라임 경험치는 고정 규칙을 따른다.
        [HideInInspector] public int EnemyExperience = 5;
        public const int SlimeExperience = 10;
        [Min(0)] public double HealthGrowth = .15, AttackGrowth = .10, RewardGrowth = .10;
        [Min(1)] public double BossHealthMultiplier = 15, BossAttackMultiplier = 3, BossRewardMultiplier = 10;

        public int Goal(int stage)
        {
            long goal = Math.Max(1, FirstBossKills) + (long)Math.Max(0, stage - 1) * Math.Max(0, KillsPerStage);
            return (int)Math.Min(int.MaxValue, goal);
        }

        public EnemyStats Stats(int stage, int baseHealth, bool boss)
        {
            double steps = Math.Max(0, stage - 1);
            var normal = new EnemyStats(
                Count(Math.Max(1, baseHealth) * (1 + Math.Max(0, HealthGrowth) * steps)),
                Count(Math.Max(1, EnemyAttack) * (1 + Math.Max(0, AttackGrowth) * steps)),
                Count(Math.Max(0, EnemyGold) * (1 + Math.Max(0, RewardGrowth) * steps)),
                SlimeExperience);
            if (!boss)
                return normal;
            return new EnemyStats(
                Count(normal.Health * Math.Max(1, BossHealthMultiplier)),
                Count(normal.Attack * Math.Max(1, BossAttackMultiplier)),
                Count(normal.Gold * Math.Max(1, BossRewardMultiplier)),
                Count(normal.Experience * Math.Max(1, BossRewardMultiplier)));
        }

        public EnemyStats Stats(int stage, int baseHealth, EnemyDefinitionDto definition)
        {
            double steps = Math.Max(0, stage - 1);
            return new EnemyStats(
                Count(Math.Max(1, baseHealth) * definition.HealthMultiplier * (1 + Math.Max(0, HealthGrowth) * steps)),
                Count(Math.Max(1, EnemyAttack) * definition.AttackMultiplier * (1 + Math.Max(0, AttackGrowth) * steps)),
                Count(Math.Max(0, EnemyGold) * definition.GoldMultiplier * (1 + Math.Max(0, RewardGrowth) * steps)),
                definition.Experience);
        }

        // 기존 int 기반 전투·자원 형식을 유지하며 장기 진행 시 넘침을 막는다.
        static int Count(double value) => (int)Math.Min(int.MaxValue, Math.Max(0, Math.Ceiling(value)));
        public static int Add(int current, int amount) => (int)Math.Min(int.MaxValue, (long)current + Math.Max(0, amount));
    }

    public readonly struct EnemyStats
    {
        public int Health
        {
            get;
        }
        public int Attack
        {
            get;
        }
        public int Gold
        {
            get;
        }
        public int Experience
        {
            get;
        }
        public EnemyStats(int health, int attack, int gold, int experience)
        {
            Health = health;
            Attack = attack;
            Gold = gold;
            Experience = experience;
        }
    }
}
