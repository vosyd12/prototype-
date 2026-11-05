#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MallowSpellpack.Editor
{
    public static class ItemBuildChecks
    {
        [MenuItem("Mallow/검증/빌드 아이템")]
        public static void RunFromMenu() => Debug.Log(Run());

        // Uses isolated inventory models. Does not enter Play, touch the scene or write player saves.
        public static string Run()
        {
            var passed = new List<string>();
            GameData.Validate(GameData.Current);
            var bag = new EquipmentInventory(81, 9, 9);
            int lens = Place(bag, "keen_lens", 0, 0);
            Place(bag, "ruin_jewel", 2, 0);
            CharacterStatsDto stats = Stats(bag);
            Check(stats.CriticalChance == GameData.Current.Player.CriticalChance + 5
                && stats.CriticalDamage == GameData.Current.Player.CriticalDamage + 20, "치명타 옵션 합산", passed);
            bag.Remove(lens);
            Check(Stats(bag).CriticalChance == GameData.Current.Player.CriticalChance, "해제 후 스탯 원복", passed);
            var hit = new AttackSnapshot { Minimum = 20, Maximum = 20, CriticalChance = 100, CriticalDamage = stats.CriticalDamage };
            Check(hit.Damage(1, Element.Neutral, default, default) == (int)(20 * stats.CriticalDamage / 100d), "타격 치명타 피해 연결", passed);

            bag = new EquipmentInventory(81, 9, 9);
            Place(bag, "pink_dumbbell", 0, 0);
            Place(bag, "honing_stone", 1, 0);
            stats = Stats(bag);
            Check(stats.MaxHealth == GameData.Current.Player.MaxHealth + 10
                && stats.PhysicalMinimum > GameData.Current.Player.PhysicalMinimum
                && stats.MagicalMinimum == Math.Min(stats.MagicalMaximum, GameData.Current.Player.MagicalMinimum + 1),
                "힘/HP/최소 공격 장비 연결", passed);
            Place(bag, "lasting_hourglass", 2, 0);
            Place(bag, "ward_emblem", 4, 0);
            Check(Stats(bag).DurationPercent == GameData.Current.Player.DurationPercent + 10
                && Stats(bag).MagicalDefense == GameData.Current.Player.MagicalDefense + 3, "지속력/마법 방어 연결", passed);

            bag = new EquipmentInventory(81, 9, 9);
            var sigils = new List<int>();
            for (int i = 0; i < 7; i++) sigils.Add(Place(bag, "magic_sigil", i, 0));
            Check(Mathf.Approximately(bag.CooldownMultiplier, .7f), "쿨타임 30% 상한", passed);
            bag.Remove(sigils[6]);
            bag.Remove(sigils[5]);
            Check(Mathf.Approximately(bag.CooldownMultiplier, .75f), "해제 후 쿨타임 캐시 갱신", passed);
            Place(bag, "resonant_crystal", 0, 1);
            Check(Mathf.Approximately(bag.CooldownMultiplier, .74f), "문양 인접 증폭", passed);

            bag = new EquipmentInventory(81, 9, 9);
            int goblin = Place(bag, "goblin", 0, 0);
            int slime = Place(bag, "slime", 5, 0);
            int banner = Place(bag, "rally_banner", 2, 0);
            Check(Mathf.Approximately(bag.PetPlacementMultiplier(goblin), 1.15f)
                && Mathf.Approximately(bag.PetPlacementMultiplier(slime), 1), "다중 칸 접촉 1회/비인접 펫 제외", passed);
            Place(bag, "resonant_crystal", 3, 0);
            Place(bag, "resonant_crystal", 4, 0);
            Check(Mathf.Approximately(bag.PetPlacementMultiplier(goblin), 1.18f), "수정 간 연쇄 증폭 금지", passed);
            bag.Place(banner, 8, 0);
            Check(Mathf.Approximately(bag.PetPlacementMultiplier(goblin), 1), "배치 이동 후 펫 버프 제거", passed);
            int food = bag.Add(new EquipmentItem(EquipmentCatalog.Find("pet_food")));
            Check(bag.FeedPet(food, goblin) && bag.Find(goblin).PetAttackBonus == 1
                && bag.Find(slime).PetAttackBonus == 0 && bag.Find(food) == null, "종류별 개별 먹이/소모", passed);
            Place(bag, "bond_necklace", 3, 4);
            Check(Stats(bag).PetDamagePercent == GameData.Current.Player.PetDamagePercent + 10, "펫 유대 장비 연결", passed);
            var restored = EquipmentInventory.Restore(bag.Capture(), bag.Columns, bag.Rows,
                PlayerSaveDto.CurrentSchemaVersion, bag.CaptureShape(), bag.ExpansionCredits);
            Check(restored.Find(goblin).Definition.PetAppearance == PetAppearance.Goblin
                && restored.Find(goblin).PetAttackBonus == 1 && restored.IsPlaced(goblin), "새 펫 정의/개별 성장 저장 복원", passed);

            bag = new EquipmentInventory(81, 9, 9);
            int staff = Place(bag, "staff", 0, 0);
            Place(bag, "earth", 1, 0);
            Place(bag, "wind", 1, 1);
            Check(Mathf.Approximately(bag.Attachment(staff).earth, .1f)
                && Mathf.Approximately(bag.Attachment(staff).wind, .1f), "신규 속성석 왼쪽 장비 연결", passed);
            Place(bag, "spell_core", 3, 0);
            Check(Mathf.Approximately(bag.MagicSkillMultiplier, 1.1f), "마법 스킬 피해 계수", passed);
            return $"빌드 아이템 검사 {passed.Count}개 통과\n" + string.Join("\n", passed);
        }

        private static int Place(EquipmentInventory bag, string definition, int x, int y)
        {
            int id = bag.Add(new EquipmentItem(EquipmentCatalog.Find(definition)));
            if (!bag.Place(id, x, y)) throw new InvalidOperationException("검증 배치 실패: " + definition);
            return id;
        }

        private static CharacterStatsDto Stats(EquipmentInventory bag)
        {
            CharacterStatsDto stats = GameData.Current.Player;
            bag.Stats(out int attack, out int health, out int defense, out _);
            stats.MaxHealth += health;
            stats.PhysicalMinimum += attack;
            stats.PhysicalMaximum += attack;
            stats.MagicalMinimum += attack;
            stats.MagicalMaximum += attack;
            stats.PhysicalDefense += defense;
            stats.MagicalDefense += defense;
            bag.ApplyBuildStats(ref stats);
            stats.PhysicalMinimum = Math.Min(stats.PhysicalMinimum, stats.PhysicalMaximum);
            stats.MagicalMinimum = Math.Min(stats.MagicalMinimum, stats.MagicalMaximum);
            return AttributeStats.Normalize(stats);
        }

        private static void Check(bool valid, string name, List<string> passed)
        {
            if (!valid) throw new InvalidOperationException("빌드 아이템 검사 실패: " + name);
            passed.Add(name);
        }
    }
}
#endif
