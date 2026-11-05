using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    public static class GameData
    {
        private static GameTablesDto current;
        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        public static GameTablesDto Current
        {
            get
            {
                if (current == null)
                {
                    Load();
                }

                return current;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            current = null;
            textures.Clear();
        }

        private static void Load()
        {
            GameDataCatalog catalog = Resources.Load<GameDataCatalog>("GameData/GameDataCatalog");
            if (catalog == null || catalog.Tables == null)
            {
                throw new InvalidOperationException("GameDataCatalog 또는 생성된 Tables.json이 없습니다. Mallow/데이터/수치 가져오기를 실행하세요.");
            }

            GameTablesDto candidate = JsonUtility.FromJson<GameTablesDto>(catalog.Tables.text);
            Validate(candidate);
            textures.Clear();
            if (catalog.Visuals != null)
            {
                foreach (GameDataCatalog.VisualBinding binding in catalog.Visuals)
                {
                    if (binding != null && !string.IsNullOrWhiteSpace(binding.Id) && binding.Texture != null)
                    {
                        textures.Add(binding.Id, binding.Texture);
                    }
                }
            }

            current = candidate;
        }

        public static Texture2D Texture(string id)
        {
            _ = Current;
            return textures.TryGetValue(id, out Texture2D texture) ? texture : null;
        }

        public static void Validate(GameTablesDto data)
        {
            Require(data != null && data.SchemaVersion == 4, "게임 수치 SchemaVersion은 4이어야 합니다.");
            Require(!string.IsNullOrWhiteSpace(data.ContentVersion), "ContentVersion이 필요합니다.");
            Require(data.Player.Attack > 0 && data.Player.MaxHealth > 0 && data.Player.Defense >= 0, "Player 기본 능력치가 올바르지 않습니다.");
            Require(data.Player.PhysicalMinimum > 0 && data.Player.PhysicalMaximum >= data.Player.PhysicalMinimum
                && data.Player.MagicalMinimum > 0 && data.Player.MagicalMaximum >= data.Player.MagicalMinimum
                && data.Player.PhysicalDefense >= 0 && data.Player.MagicalDefense >= 0
                && data.Player.CriticalChance >= 0 && data.Player.CriticalChance <= 100
                && data.Player.CriticalDamage >= 100 && data.Player.AttackSpeedPercent >= 0
                && data.Player.MoveSpeedPercent >= 0 && data.Player.PetCapacity == 1, "확장 Player 기본 능력치가 올바르지 않습니다.");
            Require(data.Enemy != null && data.Enemy.Health > 0 && Positive(data.Enemy.Speed) && Positive(data.Enemy.SpawnInterval), "Enemy 수치가 올바르지 않습니다.");
            Require(data.Stage != null && data.Stage.FirstBossKills > 0 && data.Stage.KillsPerStage >= 0
                && data.Stage.EnemyAttack >= 0 && data.Stage.EnemyGold >= 0 && Positive(data.Stage.BossIntroDuration), "Stage 수치가 올바르지 않습니다.");
            Require(NonNegative(data.Stage.HealthGrowth) && NonNegative(data.Stage.AttackGrowth)
                && NonNegative(data.Stage.RewardGrowth) && Positive(data.Stage.BossHealthMultiplier)
                && Positive(data.Stage.BossAttackMultiplier) && Positive(data.Stage.BossRewardMultiplier), "Stage 성장 배율이 올바르지 않습니다.");
            Require(data.LevelUp != null && data.LevelUp.Configured && data.LevelUp.ExperienceIncrement >= 0
                && NonNegative(data.LevelUp.ExperienceCorrection) && Positive(data.LevelUp.CardEntranceDuration)
                && data.LevelUp.DeletesPerChoice >= 0 && data.LevelUp.ExclusionsPerChoice >= 0, "LevelUp 설정이 올바르지 않습니다.");
            Require(data.DrawPrice > 0, "DrawPrice는 양수여야 합니다.");
            ValidateEnemies(data);
            Require(data.Skills != null && data.Skills.Length == 7, "Skills에는 기본 5종과 합체 2종이 필요합니다.");
            var skillIds = new HashSet<SkillId>();
            foreach (SkillDataDto skill in data.Skills)
            {
                Require(skill != null && skill.Id != SkillId.None && Enum.IsDefined(typeof(SkillId), skill.Id) && skillIds.Add(skill.Id), "Skills ID 누락 또는 중복입니다.");
                Require(!string.IsNullOrWhiteSpace(skill.Name) && Enum.IsDefined(typeof(Element), skill.Element)
                    && Positive(skill.Power) && Positive(skill.Cooldown) && Positive(skill.Size) && Positive(skill.Range), "Skills 수치가 올바르지 않습니다.");
                if (skill.Id == SkillId.WindWall || skill.Id == SkillId.FlameWall)
                {
                    Require(skill.Element == (skill.Id == SkillId.WindWall ? Element.Wind : Element.Fire)
                        && Positive(skill.Duration) && Positive(skill.HitInterval)
                        && skill.HitInterval <= skill.Duration && skill.Duration <= skill.Cooldown
                        && skill.Range < skill.Size, "바람 벽의 지속/타격 간격/두께가 올바르지 않습니다.");
                }
                if (SkillProgression.IsFusionSkill(skill.Id))
                {
                    Require((int)skill.MaterialA >= 0 && (int)skill.MaterialA < 5
                        && (int)skill.MaterialB >= 0 && (int)skill.MaterialB < 5 && skill.MaterialA != skill.MaterialB
                        && skill.RequiredRank == LevelUpRules.MaxRank, "합체 재료/요구 단계가 올바르지 않습니다.");
                    Require(skill.Id == SkillId.FlameWall
                        ? skill.MaterialA == SkillId.FireArea && skill.MaterialB == SkillId.WindWall
                        : skill.MaterialA == SkillId.WaterBolt && skill.MaterialB == SkillId.ChainLightning,
                        "승인된 합체 조합과 일치하지 않습니다.");
                }
                if (skill.Id == SkillId.ElectricOrb)
                    Require(Positive(skill.ProjectileSpeed) && Positive(skill.SpeedIncrease)
                        && skill.SpeedUpgradeLimit > 0 && skill.SpeedUpgradeLimit <= 10,
                        "전기 물방울 속도/증가량/상한이 올바르지 않습니다.");
                else
                    Require(skill.ProjectileSpeed == 0 && skill.SpeedIncrease == 0 && skill.SpeedUpgradeLimit == 0,
                        "속도 강화는 전기 물방울에만 적용합니다.");
                if (skill.Id == SkillId.ElectricOrb)
                    Require(skill.Element == Element.Lightning && Positive(skill.ChainRange)
                        && skill.ProjectileUpgradeLimit >= 1 && skill.ProjectileUpgradeLimit <= 8
                        && skill.ProjectileUpgradeCost > 0 && Positive(skill.FanAngle) && skill.FanAngle <= 120,
                        "전기 물방울의 방전/투사체 강화 수치가 올바르지 않습니다.");
                if (skill.Id == SkillId.ChainLightning)
                {
                    Require(skill.Element == Element.Lightning && skill.ChainTargets >= 1 && skill.ChainTargets <= 40
                        && Positive(skill.ChainRange), "연쇄 번개의 대상 수/전이 거리가 올바르지 않습니다.");
                }
            }

            Require(data.Equipment != null && data.Equipment.Length > 0, "Equipment가 필요합니다.");
            var equipmentIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (EquipmentDataDto item in data.Equipment)
            {
                Require(item != null && ValidId(item.Id) && equipmentIds.Add(item.Id), "Equipment ID는 소문자/숫자/_/-로 고유하게 입력하세요.");
                Require(!string.IsNullOrWhiteSpace(item.Name) && item.SellPrice > 0 && item.SellPrice < data.DrawPrice && item.Width >= 1 && item.Width <= 9
                    && item.Height >= 1 && item.Height <= 9 && item.Attack >= 0 && item.Health >= 0 && item.Defense >= 0
                    && NonNegative(item.ElementalBonus) && Enum.IsDefined(typeof(EquipmentKind), item.Kind)
                    && Enum.IsDefined(typeof(Element), item.Element) && Enum.IsDefined(typeof(EquipmentEffect), item.Effect)
                    && NonNegative(item.EffectValue), "Equipment 수치가 올바르지 않습니다.");
                Require(item.Strength >= 0 && item.MinimumAttack >= 0 && item.CriticalChance >= 0 && item.CriticalDamage >= 0
                    && item.DurationPercent >= 0 && item.PetDamagePercent >= 0 && item.MagicalDefense >= 0
                    && Enum.IsDefined(typeof(PetAppearance), item.PetAppearance)
                    && (item.Kind == EquipmentKind.Pet || item.PetAppearance == PetAppearance.Slime)
                    && Positive(item.PetAttackScale) && Positive(item.PetAttackInterval), "장비 확장 스탯/펫 설정이 올바르지 않습니다: " + item.Id);
                Require(item.Effect != EquipmentEffect.None || item.Kind == EquipmentKind.Pet
                    || item.Attack > 0 || item.Health > 0 || item.Defense > 0 || item.ElementalBonus > 0
                    || item.Strength > 0 || item.MinimumAttack > 0 || item.CriticalChance > 0 || item.CriticalDamage > 0
                    || item.DurationPercent > 0 || item.PetDamagePercent > 0 || item.MagicalDefense > 0,
                    "효과가 비어 있는 장비입니다: " + item.Id);
                Require((item.Effect == EquipmentEffect.None && item.EffectValue == 0)
                    || (item.Effect == EquipmentEffect.WeaponDamageLeft && item.Kind == EquipmentKind.Support && item.EffectValue > 0)
                    || (item.Effect == EquipmentEffect.EmptyNeighborDefense && item.Kind == EquipmentKind.Support
                        && item.Width == 1 && item.Height == 1 && item.EffectValue >= 1 && item.EffectValue == Mathf.Floor(item.EffectValue))
                    || (item.Effect == EquipmentEffect.FeedPet && item.Kind == EquipmentKind.Food
                        && item.EffectValue >= 1 && (double)item.EffectValue <= int.MaxValue && item.EffectValue == Mathf.Floor(item.EffectValue))
                    || ((item.Effect == EquipmentEffect.MagicSkillDamage || item.Effect == EquipmentEffect.CooldownReduction
                        || item.Effect == EquipmentEffect.PetDamageAdjacent || item.Effect == EquipmentEffect.AmplifySupportAdjacent)
                        && item.Kind == EquipmentKind.Support && item.EffectValue > 0 && item.EffectValue <= 1),
                    "Equipment의 효과 종류/대상/수치가 맞지 않습니다: " + item.Id);
            }

            foreach (string required in new[] { "staff", "slime", "shoes", "water", "fire" })
            {
                Require(equipmentIds.Contains(required), "기본 Equipment ID가 없습니다: " + required);
            }

            Require(data.Upgrades != null && data.Upgrades.Length == 13, "Upgrades에는 기존 투자 3종과 구매 항목 10종이 필요합니다.");
            var stats = new HashSet<UpgradeStat>();
            foreach (UpgradeDefinitionDto upgrade in data.Upgrades)
            {
                Require(upgrade != null && Enum.IsDefined(typeof(UpgradeStat), upgrade.Stat) && stats.Add(upgrade.Stat), "Upgrades Stat 누락 또는 중복입니다.");
                Require(!string.IsNullOrWhiteSpace(upgrade.Name) && upgrade.BaseCost > 0 && upgrade.CostIncrement >= 0
                    && upgrade.Increase >= 0 && upgrade.MaximumLevel >= 0
                    && upgrade.PhysicalMinimumIncrease >= 0 && upgrade.PhysicalMaximumIncrease >= 0
                    && upgrade.MagicalMinimumIncrease >= 0 && upgrade.MagicalMaximumIncrease >= 0
                    && upgrade.HealthIncrease >= 0 && upgrade.PhysicalDefenseIncrease >= 0 && upgrade.MagicalDefenseIncrease >= 0
                    && upgrade.AttackSpeedIncrease >= 0 && upgrade.CriticalChanceIncrease >= 0
                    && upgrade.FlatReductionIncrease >= 0 && upgrade.FlatReductionEveryLevels > 0
                    && upgrade.PetCapacityIncrease >= 0 && upgrade.DurationIncrease >= 0
                    && upgrade.PetDamageIncrease >= 0 && upgrade.SynergyIncrease >= 0, "Upgrades 수치가 올바르지 않습니다.");
                bool grows = upgrade.PhysicalMaximumIncrease > 0 || upgrade.MagicalMaximumIncrease > 0
                    || upgrade.HealthIncrease > 0 || upgrade.PhysicalDefenseIncrease > 0 || upgrade.MagicalDefenseIncrease > 0
                    || upgrade.AttackSpeedIncrease > 0 || upgrade.CriticalChanceIncrease > 0
                    || upgrade.FlatReductionIncrease > 0 || upgrade.PetCapacityIncrease > 0
                    || upgrade.PhysicalMinimumIncrease > 0 || upgrade.MagicalMinimumIncrease > 0
                    || upgrade.DurationIncrease > 0 || upgrade.PetDamageIncrease > 0 || upgrade.SynergyIncrease > 0;
                Require(upgrade.Stat <= UpgradeStat.Defense ? upgrade.Increase > 0 : grows,
                    "강화에 유효한 증가 효과가 필요합니다: " + upgrade.Stat);
            }
            Require(data.CandidateStats != null && data.CandidateStats.Length == 4, "후보 스탯 4종 정의가 필요합니다.");
            var candidates = new HashSet<CandidateStat>();
            foreach (CandidateStatDefinitionDto candidate in data.CandidateStats)
                Require(candidate != null && Enum.IsDefined(typeof(CandidateStat), candidate.Id)
                    && candidates.Add(candidate.Id) && !string.IsNullOrWhiteSpace(candidate.Name)
                    && candidate.Minimum <= 0 && candidate.Maximum >= 0 && candidate.Minimum < candidate.Maximum,
                    "후보 스탯 ID/범위가 올바르지 않습니다.");
        }

        private static void ValidateEnemies(GameTablesDto data)
        {
            Require(data.Enemies != null && data.Enemies.Length >= 3 && data.Enemies.Length <= 16,
                "Enemies에는 일반/군집/대형을 포함한 3~16개 정의가 필요합니다.");
            Require(data.EnemyAttacks != null && data.EnemyAttacks.Length > 0, "EnemyAttacks가 필요합니다.");
            var attacks = new Dictionary<string, EnemyAttackDto>(StringComparer.Ordinal);
            foreach (EnemyAttackDto attack in data.EnemyAttacks)
            {
                Require(attack != null && ValidId(attack.Id) && !attacks.ContainsKey(attack.Id), "EnemyAttacks ID 오류/중복입니다.");
                Require(Positive(attack.TriggerRange) && Positive(attack.Windup) && Positive(attack.Flight)
                    && Positive(attack.Height) && Positive(attack.HitRadius) && Positive(attack.Recovery)
                    && attack.Windup >= .05f && attack.Flight >= .05f && attack.Recovery >= .05f,
                    "EnemyAttacks 거리/높이/시간이 올바르지 않습니다.");
                attacks.Add(attack.Id, attack);
            }
            var definitions = new Dictionary<string, EnemyDefinitionDto>(StringComparer.Ordinal);
            foreach (EnemyDefinitionDto enemy in data.Enemies)
            {
                Require(enemy != null && ValidId(enemy.Id) && enemy.Id != "boss" && !definitions.ContainsKey(enemy.Id)
                    && !string.IsNullOrWhiteSpace(enemy.Name), "Enemies ID/이름 오류 또는 중복입니다.");
                Require(enemy.AttackId != null && attacks.ContainsKey(enemy.AttackId), "Enemies AttackId 참조가 없습니다.");
                Require(Positive(enemy.HealthMultiplier) && Positive(enemy.AttackMultiplier)
                    && Positive(enemy.SpeedMultiplier) && NonNegative(enemy.GoldMultiplier) && enemy.Experience > 0
                    && Positive(enemy.Scale) && enemy.Scale <= 3 && Positive(enemy.Radius)
                    && Positive(enemy.HopHeight) && attacks[enemy.AttackId].Height > enemy.HopHeight * enemy.Scale,
                    "Enemies 능력치/크기/일반 점프와 공격 높이가 올바르지 않습니다.");
                definitions.Add(enemy.Id, enemy);
            }
            foreach (string id in new[] { "slime", "swarm_slime", "heavy_slime" })
                Require(definitions.ContainsKey(id), "기본 몬스터 ID가 없습니다: " + id);
            EnemyDefinitionDto basic = definitions["slime"];
            Require(basic.Experience == StageRules.SlimeExperience && basic.HealthMultiplier == 1
                && basic.AttackMultiplier == 1 && basic.SpeedMultiplier == 1 && basic.GoldMultiplier == 1,
                "일반 slime은 기존 기준 배율 1·경험치 10을 유지해야 합니다.");
            Require(data.EnemySpawns != null && data.EnemySpawns.Length > 0 && data.EnemySpawns.Length <= 128,
                "EnemySpawns에 1~128개 등장 규칙이 필요합니다.");
            var spawned = new HashSet<string>();
            bool fallback = false;
            foreach (EnemySpawnDto spawn in data.EnemySpawns)
            {
                Require(spawn != null && spawn.EnemyId != null && definitions.ContainsKey(spawn.EnemyId)
                    && spawn.FirstStage >= 1 && (spawn.LastStage == 0 || spawn.LastStage >= spawn.FirstStage)
                    && spawn.Weight > 0 && spawn.Weight <= 10000 && spawn.GroupMin >= 1
                    && spawn.GroupMax >= spawn.GroupMin && spawn.GroupMax <= MallowPrototype.MaxEnemies,
                    "EnemySpawns ID/스테이지/비중/군집 수가 올바르지 않습니다.");
                spawned.Add(spawn.EnemyId);
                fallback |= spawn.EnemyId == "slime" && spawn.FirstStage == 1 && spawn.LastStage == 0;
            }
            Require(fallback, "일반 slime은 모든 스테이지에서 등장 가능한 기본 행이 필요합니다.");
            foreach (string id in definitions.Keys)
                Require(spawned.Contains(id), "등장 규칙 없는 몬스터입니다: " + id);
        }

        private static bool Positive(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value > 0;
        private static bool NonNegative(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0;

        private static bool ValidId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return false;
            }

            foreach (char character in id)
            {
                if ((character < 'a' || character > 'z') && (character < '0' || character > '9') && character != '_' && character != '-')
                {
                    return false;
                }
            }

            return true;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
