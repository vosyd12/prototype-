using System;

namespace MallowSpellpack
{
    [Serializable]
    public struct CharacterStatsDto
    {
        public int Attack;
        public int MaxHealth;
        public int Defense;
    }

    [Serializable]
    public sealed class EnemyDataDto
    {
        public int Health = 32;
        public float Speed = 1.1f;
        public float SpawnInterval = 1.2f;
    }

    [Serializable]
    public sealed class EnemyDefinitionDto
    {
        public string Id;
        public string Name;
        public string AttackId;
        public float HealthMultiplier;
        public float AttackMultiplier;
        public float SpeedMultiplier;
        public float GoldMultiplier;
        public int Experience;
        public float Scale;
        public float Radius;
        public float HopHeight;
    }

    [Serializable]
    public sealed class EnemyAttackDto
    {
        public string Id;
        public float TriggerRange;
        public float Windup;
        public float Flight;
        public float Height;
        public float HitRadius;
        public float Recovery;
    }

    [Serializable]
    public sealed class EnemySpawnDto
    {
        public string EnemyId;
        public int FirstStage;
        // 0은 마지막 스테이지 제한 없음이다.
        public int LastStage;
        public int Weight;
        public int GroupMin;
        public int GroupMax;
    }

    [Serializable]
    public sealed class SkillDataDto
    {
        public SkillId Id;
        public string Name;
        public Element Element;
        public float Power;
        public float Cooldown;
        public float Size;
        public float Range;
        public float Duration;
        public float HitInterval;
        public int ChainTargets;
        public float ChainRange;
        public SkillId MaterialA;
        public SkillId MaterialB;
        public int RequiredRank;
        public int ProjectileUpgradeLimit;
        public int ProjectileUpgradeCost;
        public float FanAngle;
    }

    [Serializable]
    public sealed class EquipmentDataDto
    {
        public string Id;
        public string Name;
        public int Width;
        public int Height;
        public int Attack;
        public int Health;
        public int Defense;
        public EquipmentKind Kind;
        public Element Element;
        public float ElementalBonus;
        public EquipmentEffect Effect;
        public float EffectValue;
    }

    public enum UpgradeStat
    {
        Attack = 0,
        MaxHealth = 1,
        Defense = 2
    }

    [Serializable]
    public sealed class UpgradeDefinitionDto
    {
        public UpgradeStat Stat;
        public string Name;
        public int BaseCost;
        public int CostIncrement;
        public int Increase;
        public int MaximumLevel;
    }

    [Serializable]
    public sealed class GameTablesDto
    {
        public int SchemaVersion = 2;
        public string ContentVersion;
        public string SourceHash;
        public int DrawPrice = 30;
        public bool HealOnHealthUpgrade;
        public bool RestoreBossBattle;
        public CharacterStatsDto Player;
        public EnemyDataDto Enemy = new EnemyDataDto();
        public EnemyDefinitionDto[] Enemies;
        public EnemyAttackDto[] EnemyAttacks;
        public EnemySpawnDto[] EnemySpawns;
        public StageRules Stage = new StageRules();
        public LevelUpRules LevelUp = new LevelUpRules();
        public SkillDataDto[] Skills;
        public EquipmentDataDto[] Equipment;
        public UpgradeDefinitionDto[] Upgrades;
    }

    [Serializable]
    public sealed class SkillStateDto
    {
        public SkillId Id;
        public int Rank;
        public int DamageLevel;
        public int SizeLevel;
        public int ProjectileLevel;
        public bool Excluded;
    }

    [Serializable]
    public sealed class SkillProgressDto
    {
        public int Level = 1;
        public int RequiredExperience;
        public int SkillChoices;
        public long SpentGold;
        public bool Choosing;
        public bool Redistributing;
        public int RedistributionRemaining;
        public SkillStateDto[] Skills;
        public SkillId[] Slots;
        public CardStateDto Selection;
    }

    [Serializable]
    public sealed class CardStateDto
    {
        public bool[] Gold;
        public bool[] Fusion;
        public SkillId[] Skills;
        public int Selected = -1;
        public int Rerolls;
        public int Deletes;
        public int Exclusions;
        public float EntranceRemaining;
        public float SelectionRemaining;
    }

    [Serializable]
    public sealed class GridCellDto
    {
        public int X;
        public int Y;
    }

    [Serializable]
    public sealed class EquipmentStateDto
    {
        public int InstanceId;
        public string DefinitionId;
        public bool Placed;
        public int X;
        public int Y;
        public int PetAttackBonus;
    }

    [Serializable]
    public sealed class UpgradeStateDto
    {
        public UpgradeStat Stat;
        public int Level;
    }

    [Serializable]
    public sealed class PlayerSaveDto
    {
        public const int CurrentSchemaVersion = 6;
        public int SchemaVersion = CurrentSchemaVersion;
        public string ContentVersion;
        public long SavedAtUtcTicks;
        public int Gold;
        public int Experience;
        public int Stage = 1;
        public int StageKills;
        public int TotalKills;
        public int Health;
        public BattlePhase Phase;
        public int BossHealth;
        public bool WaterAutomatic;
        public bool FireAutomatic;
        public bool EarthAutomatic;
        public bool WindAutomatic;
        public bool LightningAutomatic;
        public bool FlameWallAutomatic;
        public bool ElectricOrbAutomatic;
        public float WaterCooldown;
        public float FireCooldown;
        public float EarthCooldown;
        public int Columns = 3;
        public int Rows = 3;
        public EquipmentStateDto[] Equipment;
        public GridCellDto[] UnlockedCells;
        public int ExpansionCredits;
        public UpgradeStateDto[] Upgrades;
        public SkillProgressDto Skills;
    }
}
