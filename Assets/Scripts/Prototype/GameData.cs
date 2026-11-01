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
            Require(data != null && data.SchemaVersion == 1, "SchemaVersion은 1이어야 합니다.");
            Require(!string.IsNullOrWhiteSpace(data.ContentVersion), "ContentVersion이 필요합니다.");
            Require(data.Player.Attack > 0 && data.Player.MaxHealth > 0 && data.Player.Defense >= 0, "Player 기본 능력치가 올바르지 않습니다.");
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
            Require(data.Skills != null && data.Skills.Length == 3, "Skills에는 현재 스킬 3종이 필요합니다.");
            var skillIds = new HashSet<SkillId>();
            foreach (SkillDataDto skill in data.Skills)
            {
                Require(skill != null && Enum.IsDefined(typeof(SkillId), skill.Id) && skillIds.Add(skill.Id), "Skills ID 누락 또는 중복입니다.");
                Require(!string.IsNullOrWhiteSpace(skill.Name) && Enum.IsDefined(typeof(Element), skill.Element)
                    && Positive(skill.Power) && Positive(skill.Cooldown) && Positive(skill.Size) && Positive(skill.Range), "Skills 수치가 올바르지 않습니다.");
            }

            Require(data.Equipment != null && data.Equipment.Length > 0, "Equipment가 필요합니다.");
            var equipmentIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (EquipmentDataDto item in data.Equipment)
            {
                Require(item != null && ValidId(item.Id) && equipmentIds.Add(item.Id), "Equipment ID는 소문자/숫자/_/-로 고유하게 입력하세요.");
                Require(!string.IsNullOrWhiteSpace(item.Name) && item.Width >= 1 && item.Width <= 9
                    && item.Height >= 1 && item.Height <= 9 && item.Attack >= 0 && item.Health >= 0 && item.Defense >= 0
                    && NonNegative(item.ElementalBonus) && Enum.IsDefined(typeof(EquipmentKind), item.Kind)
                    && Enum.IsDefined(typeof(Element), item.Element), "Equipment 수치가 올바르지 않습니다.");
            }

            foreach (string required in new[] { "staff", "slime", "shoes", "water", "fire" })
            {
                Require(equipmentIds.Contains(required), "기본 Equipment ID가 없습니다: " + required);
            }

            Require(data.Upgrades != null && data.Upgrades.Length == 3, "Upgrades에는 능력치 3종이 필요합니다.");
            var stats = new HashSet<UpgradeStat>();
            foreach (UpgradeDefinitionDto upgrade in data.Upgrades)
            {
                Require(upgrade != null && Enum.IsDefined(typeof(UpgradeStat), upgrade.Stat) && stats.Add(upgrade.Stat), "Upgrades Stat 누락 또는 중복입니다.");
                Require(!string.IsNullOrWhiteSpace(upgrade.Name) && upgrade.BaseCost > 0 && upgrade.CostIncrement >= 0
                    && upgrade.Increase > 0 && upgrade.MaximumLevel >= 0, "Upgrades 수치가 올바르지 않습니다.");
            }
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
