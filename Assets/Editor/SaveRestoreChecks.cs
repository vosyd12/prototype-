#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MallowSpellpack.Editor
{
    public static class SaveRestoreChecks
    {
        [Serializable]
        public sealed class Report
        {
            public string Directory;
            public List<string> Passed = new List<string>();
            public List<string> Failed = new List<string>();
        }

        [Serializable]
        private sealed class Envelope
        {
            public int SchemaVersion = 1;
            public string Payload;
            public string Hash;
        }

        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("Mallow/검증/저장 복원 회귀 검사")]
        public static void RunFromMenu()
        {
            Report report = Run();
            Debug.Log($"저장 복원 검사: 통과 {report.Passed.Count}, 실패 {report.Failed.Count}\n{report.Directory}");
        }

        public static Report Run()
        {
            if (EditorApplication.isPlaying)
            {
                throw new InvalidOperationException("Play Mode를 종료한 뒤 저장 복원 검사를 실행하세요.");
            }

            string root = Path.GetFullPath(Path.Combine(Application.dataPath,
                "../Library/SaveRestoreChecks/" + Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(root);
            var report = new Report { Directory = root };
            GameTablesDto game = GameData.Current;
            LevelUpRules rules = JsonUtility.FromJson<LevelUpRules>(JsonUtility.ToJson(game.LevelUp));
            var probe = new GameObject("SaveRestoreChecks") { hideFlags = HideFlags.HideAndDontSave };
            probe.SetActive(false);
            MallowPrototype world = probe.AddComponent<MallowPrototype>();
            typeof(MallowPrototype).GetField("gameData", PrivateInstance).SetValue(world, game);
            world.LevelBalance = rules;
            world.StageBalance = JsonUtility.FromJson<StageRules>(JsonUtility.ToJson(game.Stage));
            var apply = (Func<PlayerSaveDto, bool>)Delegate.CreateDelegate(typeof(Func<PlayerSaveDto, bool>),
                world, typeof(MallowPrototype).GetMethod("ApplySavedProgress", PrivateInstance));

            try
            {
                Check(report, "backpack-boss-credits-cost-and-lifetime-cap", () =>
                {
                    var inventory = new EquipmentInventory();
                    Require(!inventory.Unlock(new Vector2Int(3, 0)), "재화 없이 해금됨");
                    for (int i = 0; i < 36; i++)
                        Require(inventory.GrantBossExpansion() == 2, "보스 보상 2개 누락");
                    Require(inventory.ExpansionCredits == 72 && inventory.GrantBossExpansion() == 0,
                        "추가 72칸 한도 초과");
                    for (int x = 3; x < 75; x++)
                        Require(inventory.Unlock(new Vector2Int(x, 0)), "연결된 비정형 해금 실패");
                    Require(inventory.UnlockedCount == 81 && inventory.ExpansionCredits == 0
                        && inventory.GrantBossExpansion() == 0 && !inventory.Unlock(new Vector2Int(75, 0)),
                        "81칸 이후 보상/해금 또는 재화 중복 소비");
                    var restored = EquipmentInventory.Restore(inventory.Capture(), inventory.Columns, inventory.Rows,
                        6, inventory.CaptureShape(), inventory.ExpansionCredits);
                    Require(restored.Columns == 75 && restored.IsUnlocked(74, 0)
                        && !restored.IsUnlocked(74, 1), "9칸 너비를 넘는 모양 복원 실패");
                });
                Check(report, "backpack-negative-cell-and-hole-placement-roundtrip", () =>
                {
                    var inventory = new EquipmentInventory();
                    int staff = inventory.Add(new EquipmentItem(EquipmentCatalog.Find("staff")));
                    inventory.Place(staff, 0, 0);
                    inventory.GrantBossExpansion();
                    Require(!inventory.Unlock(new Vector2Int(-1, -1)) && inventory.ExpansionCredits == 2,
                        "대각선만 연결된 칸 해금/차감");
                    Require(inventory.Unlock(new Vector2Int(-1, 0)) && inventory.ExpansionCredits == 1
                        && !inventory.Unlock(new Vector2Int(-1, 0)), "해금 비용/중복 오류");
                    Require(!inventory.Place(staff, -1, 0) && inventory.AtCell(0, 0) == staff,
                        "장비의 일부가 잠긴 구멍에 배치되거나 실패 후 기존 배치 유실");
                    var restored = EquipmentInventory.Restore(inventory.Capture(), inventory.Columns, inventory.Rows,
                        6, inventory.CaptureShape(), inventory.ExpansionCredits);
                    Require(restored.IsUnlocked(-1, 0) && !restored.IsUnlocked(-1, 1)
                        && restored.ExpansionCredits == 1 && restored.AtCell(0, 0) == staff, "모양/재화/배치 불일치");
                });
                Check(report, "backpack-legacy-rectangle-retains-layout-without-retroactive-credits", () =>
                {
                    for (int version = 1; version <= 5; version++)
                    {
                        PlayerSaveDto data = CreateFixture(version);
                        data.Columns = 5;
                        data.UnlockedCells = null;
                        data.ExpansionCredits = 72;
                        Require(apply(data) && world.Inventory.UnlockedCount == 15
                            && world.Inventory.ExpansionCredits == 0 && world.Inventory.AtCell(0, 0) != 0,
                            "이전 직사각형 유실 또는 소급 재화 지급");
                    }
                });
                Check(report, "backpack-malformed-shape-protects-save", () =>
                {
                    PlayerSaveDto missing = CreateFixture();
                    missing.UnlockedCells = null;
                    AssertRejected(root, "missing-shape", missing, apply);
                    PlayerSaveDto duplicate = CreateFixture();
                    duplicate.UnlockedCells[1] = duplicate.UnlockedCells[0];
                    AssertRejected(root, "duplicate-shape", duplicate, apply);
                    PlayerSaveDto disconnected = CreateFixture();
                    var shape = new List<GridCellDto>(disconnected.UnlockedCells) { new GridCellDto { X = 10, Y = 10 } };
                    disconnected.UnlockedCells = shape.ToArray();
                    disconnected.Columns = disconnected.Rows = 11;
                    AssertRejected(root, "disconnected-shape", disconnected, apply);
                    PlayerSaveDto overBudget = CreateFixture();
                    overBudget.ExpansionCredits = 73;
                    AssertRejected(root, "shape-over-budget", overBudget, apply);
                });
                Check(report, "backpack-locked-neighbor-is-not-guard-empty-cell", () =>
                {
                    var inventory = new EquipmentInventory();
                    int guard = inventory.Add(new EquipmentItem(EquipmentCatalog.Find("guard_charm")));
                    inventory.GrantBossExpansion();
                    inventory.Unlock(new Vector2Int(-1, 0));
                    inventory.Place(guard, -1, 0);
                    Require(inventory.EmptyNeighborCount(guard, new Vector2Int(-1, 0)) == 1,
                        "비정형 배낭 밖을 빈칸 방어로 합산");
                });
                Check(report, "inventory-catalyst-stacks-without-two-source-cap", () =>
                {
                    var inventory = new EquipmentInventory(81, 9, 9);
                    int staff = inventory.Add(new EquipmentItem(new EquipmentDefinition("check_staff", "지팡이", 1, 3, 1, 0, 0, EquipmentKind.Staff)));
                    Require(inventory.Place(staff, 0, 0), "지팡이 배치 실패");
                    for (int y = 0; y < 3; y++)
                    {
                        int source = inventory.Add(new EquipmentItem(EquipmentCatalog.Find("catalyst")));
                        Require(inventory.Place(source, 1, y), "촉매 배치 실패");
                    }
                    Require(Math.Abs(inventory.AttackDamageMultiplier - 1.3f) < .001f && inventory.Synergies.Count == 3,
                        "촉매 3개가 같은 다칸 지팡이에 합산되지 않음");
                    int sourceId = inventory.Synergies[0].SourceId;
                    Require(inventory.Remove(sourceId) && Math.Abs(inventory.AttackDamageMultiplier - 1.2f) < .001f,
                        "해제 후 효과가 남음");
                });
                Check(report, "inventory-guard-counts-four-real-empty-neighbors", () =>
                {
                    var inventory = new EquipmentInventory();
                    int guard = inventory.Add(new EquipmentItem(EquipmentCatalog.Find("guard_charm")));
                    Require(inventory.Place(guard, 1, 1), "부적 배치 실패");
                    inventory.Stats(out _, out _, out int defense, out _);
                    Require(defense == 4, "빈칸 4개를 +4로 계산하지 않음");
                    Require(inventory.Place(guard, 0, 0), "모서리 이동 실패");
                    inventory.Stats(out _, out _, out defense, out _);
                    Require(defense == 2, "배낭 밖을 빈칸으로 계산함");
                    Require(!inventory.Place(guard, -1, 0) && inventory.EmptyNeighborCount(guard, Vector2Int.zero) == 2,
                        "잘못된 드롭이 배치를 변경함");
                });
                Check(report, "inventory-food-consumed-once-and-pet-growth-roundtrips", () =>
                {
                    var inventory = new EquipmentInventory();
                    int pet = inventory.Add(new EquipmentItem(EquipmentCatalog.Find("slime")));
                    int food = inventory.Add(new EquipmentItem(EquipmentCatalog.Find("pet_food")));
                    Require(inventory.Place(pet, 0, 0) && inventory.FeedPet(food, pet), "먹이 적용 실패");
                    Require(inventory.Find(food) == null && !inventory.FeedPet(food, pet)
                        && inventory.Find(pet).PetAttackBonus == 1 && inventory.PetAttack(10) == 5,
                        "먹이 중복 적용/미소모 또는 공격 +1 오류");
                    var restored = EquipmentInventory.Restore(inventory.Capture(), 3, 3);
                    Require(restored.ActivePetId == pet && restored.Find(pet).PetAttackBonus == 1
                        && restored.Find(food) == null, "펫 성장/소모 복원 실패");
                });
                Check(report, "inventory-food-invalid-target-preserves-both-items", () =>
                {
                    var inventory = new EquipmentInventory();
                    int pet = inventory.Add(new EquipmentItem(EquipmentCatalog.Find("slime")));
                    int food = inventory.Add(new EquipmentItem(EquipmentCatalog.Find("pet_food")));
                    int staff = inventory.Add(new EquipmentItem(EquipmentCatalog.Find("staff")));
                    Require(!inventory.FeedPet(food, pet) && !inventory.FeedPet(food, staff)
                        && inventory.Find(food) != null && inventory.Find(pet).PetAttackBonus == 0,
                        "보관 중 펫/잘못된 대상이 먹이를 소비함");
                    PlayerSaveDto invalid = CreateFixture();
                    invalid.Equipment[0].PetAttackBonus = 1;
                    AssertRejected(root, "non-pet-growth", invalid, apply);
                });
                Check(report, "version-four-pet-migrates-with-zero-growth", () =>
                {
                    PlayerSaveDto data = CreateFixture(4);
                    Require(apply(data), "형식 4 복원 실패");
                    foreach (EquipmentItem item in world.Inventory.Items)
                        Require(item.PetAttackBonus == 0, "이전 펫에 임의 성장 지급");
                });
                Check(report, "current-normal-growth-and-equipment", () =>
                {
                    PlayerSaveDto data = CreateFixture();
                    PlayerSaveStore store = Write(root, "normal", data);
                    Require(store.TryLoad(apply, out bool recovered) && !recovered, "정상 저장 복원 실패");
                    Require(!world.CardSelectionOpen && world.Gold == data.Gold && world.Experience == data.Experience
                        && world.Stage == data.Stage && world.Kills == data.TotalKills, "성장 상태 불일치");
                    Require(world.Inventory.AtCell(0, 0) == data.Equipment[0].InstanceId
                        && world.Inventory.Capture().Length == data.Equipment.Length, "보유/배치 불일치");
                    Require(world.Permanent.Capture()[0].Level == data.Upgrades[0].Level
                        && world.Skills.Enhancement(SkillId.WaterBolt, false) == 2
                        && world.Skills.SpentEnhancementGold == 60, "투자 상태 불일치");
                    Require(world.BoltAutomatic && world.AreaAutomatic && !store.WritesBlocked, "자동 설정/기록 상태 불일치");
                });

                Check(report, "legacy-empty-selection-migration", () =>
                {
                    PlayerSaveDto data = CreateFixture(1);
                    PlayerSaveStore store = Write(root, "legacy-empty", data);
                    string before = File.ReadAllText(store.Path);
                    Require(store.TryLoad(apply, out bool recovered) && !recovered && !world.CardSelectionOpen,
                        "이전 빈 선택 객체를 선택 없음으로 복원하지 못함");
                    Require(before == File.ReadAllText(store.Path)
                        && Directory.GetFiles(Path.GetDirectoryName(store.Path), "*.invalid-*").Length == 0,
                        "정상 이전 저장을 변조/손상 처리함");
                });

                Check(report, "reconnect-clears-inflated-skill-cooldowns", () =>
                {
                    foreach (int version in new[] { 1, 2, PlayerSaveDto.CurrentSchemaVersion })
                    {
                        PlayerSaveDto data = CreateFixture(version);
                        data.WaterCooldown = 80;
                        data.FireCooldown = 103;
                        data.EarthCooldown = 101;
                        PlayerSaveStore store = Write(root, "cooldown-reset-" + version, data);
                        Require(store.TryLoad(apply, out _) && world.BoltRemaining == 0
                            && world.AreaRemaining == 0 && world.EarthRemaining == 0
                            && world.WindRemaining == 0 && world.LightningRemaining == 0,
                            "재접속 시 이전 쿨다운을 초기화하지 않음");
                        Require(world.BoltAutomatic && world.AreaAutomatic && world.Gold == data.Gold,
                            "쿨다운 초기화가 자동 설정/성장을 변경함");
                    }
                });

                Check(report, "current-active-selection", () => AssertChoice(root, "current-choice", PlayerSaveDto.CurrentSchemaVersion, rules, apply, world));
                Check(report, "version-two-active-selection", () => AssertChoice(root, "version-two-choice", 2, rules, apply, world));
                Check(report, "legacy-active-selection", () => AssertChoice(root, "legacy-choice", 1, rules, apply, world));

                Check(report, "redistribution-investment-preserved", () =>
                {
                    PlayerSaveDto data = CreateFixture();
                    var skills = new SkillProgression(rules, true);
                    skills.Restore(data.Skills, rules, 100);
                    Require(skills.BeginRedistribution(rules, 100, out long refund) && refund == 60,
                        "재분배 준비 실패");
                    data.Skills = skills.Capture(rules, 100.2f);
                    PlayerSaveStore store = Write(root, "redistribution", data);
                    Require(store.TryLoad(apply, out _) && world.Skills.Redistributing
                        && world.Skills.RedistributionRemaining == 2 && world.Skills.SpentEnhancementGold == 0,
                        "재분배 회차/원장 불일치");
                });

                Check(report, "capture-time-bounded-at-long-session", () =>
                {
                    var skills = new SkillProgression(rules, true);
                    Require(skills.Begin(10000, rules, 32768, out _), "선택 시작 실패");
                    SkillProgressDto saved = skills.Capture(rules, 32768);
                    Require(saved.Selection.EntranceRemaining <= Mathf.Max(.1f, rules.CardEntranceDuration)
                        && saved.Selection.SelectionRemaining <= Mathf.Max(.1f, rules.CardEntranceDuration) + LevelUpRules.SelectionSeconds,
                        "부동소수점 오차로 제한시간 초과 저장");
                    var restored = new SkillProgression(rules, true);
                    restored.Restore(JsonUtility.FromJson<SkillProgressDto>(JsonUtility.ToJson(saved)), rules, 0);
                    Require(restored.Choosing, "장시간 플레이의 선택 복원 실패");
                });

                Check(report, "legacy-small-time-rounding", () =>
                {
                    PlayerSaveDto data = CreateChoice(rules, 1);
                    data.Skills.Selection.EntranceRemaining = rules.CardEntranceDuration + .001f;
                    data.Skills.Selection.SelectionRemaining = rules.CardEntranceDuration + LevelUpRules.SelectionSeconds + .001f;
                    PlayerSaveStore store = Write(root, "legacy-rounding", data);
                    Require(store.TryLoad(apply, out _) && world.CardSelectionOpen
                        && world.Skills.SelectionDeadline - Time.unscaledTime <= rules.CardEntranceDuration + LevelUpRules.SelectionSeconds + .0001f,
                        "이전 시간 반올림 호환/상한 제한 실패");
                });

                Check(report, "reject-active-with-empty-selection", () =>
                {
                    PlayerSaveDto data = CreateFixture();
                    data.Skills.Choosing = true;
                    AssertRejected(root, "active-empty", data, apply);
                });
                Check(report, "reject-inactive-with-real-cards", () =>
                {
                    PlayerSaveDto data = CreateChoice(rules);
                    data.Skills.Choosing = false;
                    AssertRejected(root, "inactive-real", data, apply);
                });
                Check(report, "reject-partial-legacy-selection", () =>
                {
                    PlayerSaveDto data = CreateFixture(1);
                    data.Skills.Selection = new CardStateDto { Gold = new bool[1], Skills = new SkillId[0] };
                    AssertRejected(root, "legacy-partial", data, apply);
                });
                Check(report, "reject-invalid-card-id", () =>
                {
                    PlayerSaveDto data = CreateChoice(rules);
                    data.Skills.Selection.Skills[0] = (SkillId)999;
                    data.Skills.Selection.Gold[0] = false;
                    AssertRejected(root, "invalid-card", data, apply);
                });
                Check(report, "reject-excessive-selection-time", () =>
                {
                    PlayerSaveDto data = CreateChoice(rules);
                    data.Skills.Selection.SelectionRemaining = 600;
                    AssertRejected(root, "excessive-time", data, apply);
                });
                Check(report, "reject-unknown-schema", () =>
                {
                    PlayerSaveDto data = CreateFixture();
                    data.SchemaVersion = 999;
                    AssertRejected(root, "unknown-schema", data, apply);
                });

                Check(report, "both-invalid-preserve-and-block-writes", () =>
                {
                    var store = new PlayerSaveStore(Path.Combine(root, "both-invalid"));
                    Directory.CreateDirectory(Path.GetDirectoryName(store.Path));
                    File.WriteAllText(store.Path, "invalid-primary");
                    File.WriteAllText(store.Path + ".bak", "invalid-backup");
                    Require(!store.TryLoad(apply, out _) && store.WritesBlocked, "실패한 저장 기록 미차단");
                    Require(!store.Save(CreateFixture()) && File.ReadAllText(store.Path) == "invalid-primary"
                        && File.ReadAllText(store.Path + ".bak") == "invalid-backup", "실패 원본 덮어쓰기");
                });

                Check(report, "backup-recovery-does-not-back-up-invalid-primary", () =>
                {
                    PlayerSaveDto data = CreateFixture();
                    PlayerSaveStore store = Write(root, "recover-backup", data);
                    File.Copy(store.Path, store.Path + ".bak");
                    string backup = File.ReadAllText(store.Path + ".bak");
                    File.WriteAllText(store.Path, "invalid-primary");
                    Require(store.TryLoad(apply, out bool recovered) && recovered && !store.WritesBlocked,
                        "유효 백업 복원 실패");
                    data.Gold++;
                    Require(store.Save(data), "복구 후 기록 실패: " + store.LastError);
                    Require(backup == File.ReadAllText(store.Path + ".bak"),
                        "복구 기록이 유효 백업을 손상 원본으로 교체함");
                    Require(new PlayerSaveStore(Path.GetDirectoryName(store.Path)).TryLoad(apply, out recovered)
                        && !recovered && world.Gold == data.Gold, "복구 후 새 주 저장 재접속 실패");
                });

                Check(report, "missing-primary-valid-backup", () =>
                {
                    var store = new PlayerSaveStore(Path.Combine(root, "backup-only"));
                    Directory.CreateDirectory(Path.GetDirectoryName(store.Path));
                    WriteEnvelope(store.Path + ".bak", CreateFixture());
                    Require(store.TryLoad(apply, out bool recovered) && recovered, "백업만 있는 저장 복원 실패");
                });
                Check(report, "existing-profile-requires-validated-load", () =>
                {
                    PlayerSaveDto data = CreateFixture();
                    PlayerSaveStore store = Write(root, "load-required", data);
                    string original = File.ReadAllText(store.Path);
                    Require(!store.Save(data) && store.WritesBlocked && original == File.ReadAllText(store.Path),
                        "검증하지 않은 기존 저장을 덮어씀");
                    Require(store.TryLoad(apply, out _) && store.Save(data), "검증 후 기록까지 차단함");
                });
                Check(report, "locked-primary-keeps-backup-write-protected", () =>
                {
                    PlayerSaveDto data = CreateFixture();
                    PlayerSaveStore store = Write(root, "locked-primary", data);
                    File.Copy(store.Path, store.Path + ".bak");
                    using (var locked = new FileStream(store.Path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        Require(store.TryLoad(apply, out bool recovered) && recovered && store.WritesBlocked
                            && !store.Save(data), "원본 보존 실패 뒤 기록을 허용함");
                    }
                });
                Check(report, "hash-mismatch-is-rejected", () =>
                {
                    PlayerSaveStore store = Write(root, "hash-mismatch", CreateFixture());
                    string original = File.ReadAllText(store.Path).Replace("\\\"Gold\\\":123", "\\\"Gold\\\":999");
                    File.WriteAllText(store.Path, original);
                    Require(!store.TryLoad(apply, out _) && store.WritesBlocked
                        && original == File.ReadAllText(store.Path), "해시 불일치 저장을 허용하거나 변조함");
                });
                Check(report, "archive-only-is-not-a-new-profile", () =>
                {
                    var store = new PlayerSaveStore(Path.Combine(root, "archive-only"));
                    Directory.CreateDirectory(Path.GetDirectoryName(store.Path));
                    File.WriteAllText(store.Path + ".invalid-previous", "preserved");
                    Require(!store.TryLoad(apply, out _) && store.WritesBlocked && !store.Save(CreateFixture())
                        && !File.Exists(store.Path), "보존 사본을 새 진행으로 가림");
                });
                Check(report, "new-profile-can-save", () =>
                {
                    var store = new PlayerSaveStore(Path.Combine(root, "new-profile"));
                    Require(!store.TryLoad(apply, out _) && !store.WritesBlocked && store.Save(CreateFixture()),
                        "새 사용자 기록 차단");
                    Require(new PlayerSaveStore(Path.GetDirectoryName(store.Path)).TryLoad(apply, out _),
                        "새 저장 왕복 실패");
                });
                Check(report, "legacy-migrates-to-current-on-save", () =>
                {
                    PlayerSaveDto data = CreateFixture(1);
                    PlayerSaveStore store = Write(root, "upgrade", data);
                    Require(store.TryLoad(apply, out _), "이전 저장 이행 실패");
                    data.SchemaVersion = PlayerSaveDto.CurrentSchemaVersion;
                    data.Skills = world.Skills.Capture(rules, Time.unscaledTime);
                    Require(store.Save(data) && store.TryLoad(apply, out _) && !world.CardSelectionOpen,
                        "새 형식 재저장/재접속 실패");
                });
                Check(report, "invalid-load-does-not-partially-commit-world", () =>
                {
                    PlayerSaveDto valid = CreateFixture();
                    Require(apply(valid), "선행 정상 적용 실패");
                    int gold = world.Gold;
                    EquipmentInventory inventory = world.Inventory;
                    PlayerSaveDto invalid = CreateFixture();
                    invalid.Gold = 999999;
                    invalid.Skills.Skills[0].Id = (SkillId)999;
                    AssertRejected(root, "partial-commit", invalid, apply);
                    Require(world.Gold == gold && ReferenceEquals(world.Inventory, inventory), "실패 후보가 월드에 일부 적용됨");
                });
                Check(report, "legacy-three-skills-expand-without-granting-new-skills", () =>
                {
                    foreach (int version in new[] { 1, 2 })
                    {
                        PlayerSaveDto data = CreateFixture(version);
                        Require(apply(data) && world.Skills.Definitions.Count == 7
                            && world.Skills.Rank(SkillId.WindWall) == 0 && world.Skills.Rank(SkillId.ChainLightning) == 0
                            && world.Skills.Enhancement(SkillId.WaterBolt, false) == 2 && world.Gold == data.Gold,
                            "이전 저장 이행이 새 스킬을 지급하거나 기존 투자를 변경함");
                    }
                });
                Check(report, "new-skills-and-automatic-settings-roundtrip", () =>
                {
                    PlayerSaveDto data = CreateFixture();
                    foreach (SkillStateDto state in data.Skills.Skills)
                    {
                        if (state.Id == SkillId.WindWall || state.Id == SkillId.ChainLightning)
                        {
                            state.Rank = 2;
                            state.SizeLevel = 1;
                        }
                    }
                    data.WindAutomatic = data.LightningAutomatic = true;
                    PlayerSaveStore store = Write(root, "five-skills", data);
                    Require(store.TryLoad(apply, out _) && world.WindAutomatic && world.LightningAutomatic
                        && world.Skills.Rank(SkillId.WindWall) == 2 && world.Skills.Rank(SkillId.ChainLightning) == 2
                        && world.Skills.Enhancement(SkillId.WindWall, true) == 1, "바람/번개 상태 복원 실패");
                    Require(world.Skills.BeginRedistribution(rules, 100, out _)
                        && world.Skills.Rank(SkillId.WindWall) == 0 && world.Skills.Rank(SkillId.ChainLightning) == 0,
                        "재분배가 바람/번개 획득을 초기화하지 않음");
                });
                Check(report, "current-missing-new-skill-is-rejected", () =>
                {
                    PlayerSaveDto data = CreateFixture();
                    data.Skills.Skills = Array.FindAll(data.Skills.Skills, state => state.Id != SkillId.WindWall);
                    AssertRejected(root, "missing-wind", data, apply);
                });
                Check(report, "version-three-five-skills-migrate", () =>
                {
                    PlayerSaveDto data = CreateFixture(3);
                    Require(apply(data) && world.Skills.Rank(SkillId.FlameWall) == 0
                        && world.Skills.Rank(SkillId.ElectricOrb) == 0 && world.Skills.SlotSkill(0) == SkillId.WaterBolt,
                        "기존 5종의 합체/슬롯 이행 실패");
                });
                Check(report, "fusion-card-replaces-two-slots-without-refund-or-transfer", () =>
                {
                    PlayerSaveDto data = CreateFusionChoice(rules, SkillId.FlameWall);
                    Require(apply(data), "합체 선택 복원 실패");
                    long spent = world.Skills.SpentEnhancementGold;
                    Require(world.Skills.Resolve(false, rules, Time.unscaledTime + .01f, out SkillCard card) && card.IsFusion,
                        "합체 확정 실패");
                    Require(world.Gold == data.Gold && world.Skills.SpentEnhancementGold == spent
                        && world.Skills.Rank(SkillId.FlameWall) == 1 && !world.Skills.IsActive(SkillId.FireArea)
                        && !world.Skills.IsActive(SkillId.WindWall) && world.Skills.SlotSkill(1) == SkillId.FlameWall
                        && world.Skills.SlotSkill(3) == SkillId.None
                        && world.Skills.Enhancement(SkillId.FlameWall, false) == 0, "합체 환급/승계/슬롯 오류");
                    Require(!world.Skills.Resolve(false, rules, Time.unscaledTime + .02f, out _), "합체 중복 반영");
                });
                Check(report, "electric-projectile-upgrade-is-independent-and-bounded", () =>
                {
                    Require(apply(CreateFusionChoice(rules, SkillId.ElectricOrb)), "전기 합체 준비 실패");
                    Require(world.Skills.Resolve(false, rules, Time.unscaledTime + .01f, out _), "전기 합체 실패");
                    Require(world.Skills.Enhance(SkillId.ElectricOrb, SkillUpgradeType.ProjectileCount, 1000, out int cost)
                        && cost == 60 && world.Skills.ProjectileCount(SkillId.ElectricOrb) == 2,
                        "투사체 강화 비용/개수 불일치");
                    int limit = world.Skills.UpgradeLimit(SkillId.ElectricOrb, SkillUpgradeType.ProjectileCount);
                    for (int i = 1; i < limit; i++)
                        Require(world.Skills.Enhance(SkillId.ElectricOrb, SkillUpgradeType.ProjectileCount, int.MaxValue, out _), "투사체 성장 실패");
                    Require(!world.Skills.Enhance(SkillId.ElectricOrb, SkillUpgradeType.ProjectileCount, int.MaxValue, out _)
                        && !world.Skills.Enhance(SkillId.WaterBolt, false, int.MaxValue, out _), "상한/소모 원본 강화 허용");
                });
                Check(report, "fusion-choice-requires-both-material-ranks", () =>
                {
                    PlayerSaveDto data = CreateFusionChoice(rules, SkillId.FlameWall);
                    Array.Find(data.Skills.Skills, state => state.Id == SkillId.WindWall).Rank = 4;
                    AssertRejected(root, "fusion-condition", data, apply);
                });
                Check(report, "current-fusion-choice-flags-required", () =>
                {
                    PlayerSaveDto data = CreateFusionChoice(rules, SkillId.FlameWall);
                    data.Skills.Selection.Fusion = null;
                    AssertRejected(root, "fusion-flag", data, apply);
                });
                Check(report, "current-duplicate-slot-rejected", () =>
                {
                    PlayerSaveDto data = CreateFixture();
                    data.Skills.Slots[1] = data.Skills.Slots[0];
                    AssertRejected(root, "duplicate-slot", data, apply);
                });
                Check(report, "fusion-investment-and-auto-roundtrip", () =>
                {
                    PlayerSaveDto data = CreateFusionChoice(rules, SkillId.ElectricOrb);
                    Require(apply(data) && world.Skills.Resolve(false, rules, Time.unscaledTime + .01f, out _), "합체 준비 실패");
                    Require(world.Skills.Enhance(SkillId.ElectricOrb, SkillUpgradeType.ProjectileCount, 1000, out _), "투사체 투자 실패");
                    data.Skills = world.Skills.Capture(rules, Time.unscaledTime);
                    data.ElectricOrbAutomatic = true;
                    PlayerSaveStore store = Write(root, "fusion-roundtrip", data);
                    Require(store.TryLoad(apply, out _) && world.ElectricOrbAutomatic
                        && world.Skills.ProjectileCount(SkillId.ElectricOrb) == 2
                        && world.Skills.IsConsumed(SkillId.WaterBolt), "합체 저장 왕복 실패");
                    Require(world.Skills.BeginRedistribution(rules, 100, out long refund) && refund == 120
                        && !world.Skills.IsConsumed(SkillId.WaterBolt) && world.Skills.Rank(SkillId.ElectricOrb) == 0,
                        "재분배 원장/합체 해제 실패");
                });
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(probe);
                File.WriteAllText(Path.Combine(root, "report.json"), JsonUtility.ToJson(report, true));
            }

            return report;
        }

        public static PlayerSaveDto CreateFixture() => CreateFixture(PlayerSaveDto.CurrentSchemaVersion);

        private static PlayerSaveDto CreateFusionChoice(LevelUpRules rules, SkillId result)
        {
            PlayerSaveDto data = CreateFixture();
            SkillDataDto definition = Array.Find(GameData.Current.Skills, skill => skill.Id == result);
            Array.Find(data.Skills.Skills, state => state.Id == definition.MaterialA).Rank = 5;
            Array.Find(data.Skills.Skills, state => state.Id == definition.MaterialB).Rank = 5;
            data.Skills.Choosing = true;
            data.Skills.SkillChoices = 10;
            data.Skills.Selection = new CardStateDto
            {
                Gold = new bool[3], Fusion = new[] { true, true, true }, Skills = new[] { result, result, result },
                Selected = 0, Rerolls = 1, Deletes = 1, Exclusions = 1, SelectionRemaining = 4
            };
            return data;
        }

        private static PlayerSaveDto CreateFixture(int version)
        {
            GameTablesDto game = GameData.Current;
            var inventory = new EquipmentInventory();
            int staff = inventory.Add(new EquipmentItem(EquipmentCatalog.Find("staff")));
            int water = inventory.Add(new EquipmentItem(EquipmentCatalog.Find("water")));
            inventory.Add(new EquipmentItem(EquipmentCatalog.Find("slime")));
            inventory.Place(staff, 0, 0);
            inventory.Place(water, 1, 0);
            var permanent = new PermanentProgression(game.Upgrades);
            permanent.TryBuy(UpgradeStat.Strength, 10000, out _);
            UpgradeStateDto[] upgrades = permanent.Capture();
            if (version < 7)
            {
                upgrades = Array.FindAll(upgrades, entry => entry.Stat <= UpgradeStat.Defense);
                Array.Find(upgrades, entry => entry.Stat == UpgradeStat.Attack).Level = 1;
            }
            else if (version == 7)
                upgrades = Array.FindAll(upgrades, entry => entry.Stat <= UpgradeStat.Affection);
            SkillProgressDto skills = new SkillProgression(game.LevelUp, true).Capture(game.LevelUp, 100);
            skills.Level = 3;
            skills.RequiredExperience = game.LevelUp.NextCost(game.LevelUp.NextCost(game.LevelUp.FirstExperienceCost));
            skills.SkillChoices = 2;
            skills.SpentGold = 60;
            skills.Skills[0].DamageLevel = 2;
            if (version < 3)
                skills.Skills = Array.FindAll(skills.Skills,
                    state => state.Id != SkillId.WindWall && state.Id != SkillId.ChainLightning);
            if (version < 4)
            {
                skills.Skills = Array.FindAll(skills.Skills, state => !SkillProgression.IsFusionSkill(state.Id));
                skills.Slots = null;
            }
            return new PlayerSaveDto
            {
                SchemaVersion = version,
                ContentVersion = game.ContentVersion, Gold = 123, Experience = 400, Health = 37,
                Stage = 2, StageKills = 4, TotalKills = 31, WaterAutomatic = true, FireAutomatic = true,
                WaterCooldown = .5f, FireCooldown = 1.5f, Columns = 3, Rows = 3,
                Equipment = inventory.Capture(), UnlockedCells = inventory.CaptureShape(),
                ExpansionCredits = inventory.ExpansionCredits, Upgrades = upgrades, Skills = skills
            };
        }

        private static PlayerSaveDto CreateChoice(LevelUpRules rules, int version = PlayerSaveDto.CurrentSchemaVersion)
        {
            PlayerSaveDto data = CreateFixture(version);
            var skills = new SkillProgression(rules, true);
            Require(skills.Begin(10000, rules, 100, out _), "카드 선택 시작 실패");
            Require(skills.Select(1, rules, 101), "선택 미리보기 실패");
            data.Skills = skills.Capture(rules, 101);
            if (version < 3)
            {
                data.Skills.Skills = Array.FindAll(data.Skills.Skills,
                    state => state.Id != SkillId.WindWall && state.Id != SkillId.ChainLightning);
                for (int slot = 0; slot < data.Skills.Selection.Skills.Length; slot++)
                    if (data.Skills.Selection.Skills[slot] == SkillId.WindWall
                        || data.Skills.Selection.Skills[slot] == SkillId.ChainLightning)
                        data.Skills.Selection.Skills[slot] = SkillId.WaterBolt;
            }
            if (version < 4)
            {
                data.Skills.Skills = Array.FindAll(data.Skills.Skills, state => !SkillProgression.IsFusionSkill(state.Id));
                data.Skills.Slots = null;
                data.Skills.Selection.Fusion = null;
            }
            return data;
        }

        private static void AssertChoice(string root, string name, int version, LevelUpRules rules,
            Func<PlayerSaveDto, bool> apply, MallowPrototype world)
        {
            PlayerSaveDto data = CreateChoice(rules, version);
            PlayerSaveStore store = Write(root, name, data);
            Require(store.TryLoad(apply, out _) && world.CardSelectionOpen && world.Skills.Selected == 1
                && world.Skills.RerollsRemaining == data.Skills.Selection.Rerolls, "선택 상태/도구 복원 실패");
            for (int slot = 0; slot < data.Skills.Selection.Skills.Length; slot++)
            {
                SkillCard card = world.Skills.Cards[slot];
                Require(card.IsGold == data.Skills.Selection.Gold[slot]
                    && (card.IsGold || card.Skill == data.Skills.Selection.Skills[slot]), "저장된 카드 후보/순서 불일치");
            }
            Require(Mathf.Abs(world.Skills.SelectionDeadline - Time.unscaledTime
                - data.Skills.Selection.SelectionRemaining) < .01f, "남은 선택 시간 불일치");
        }

        private static PlayerSaveStore Write(string root, string name, PlayerSaveDto data)
        {
            var store = new PlayerSaveStore(Path.Combine(root, name));
            Directory.CreateDirectory(Path.GetDirectoryName(store.Path));
            WriteEnvelope(store.Path, data);
            return store;
        }

        private static void AssertRejected(string root, string name, PlayerSaveDto data,
            Func<PlayerSaveDto, bool> apply)
        {
            PlayerSaveStore store = Write(root, name, data);
            string original = File.ReadAllText(store.Path);
            Require(!store.TryLoad(apply, out _) && store.WritesBlocked, "잘못된 저장을 허용함");
            Require(!store.Save(CreateFixture()) && original == File.ReadAllText(store.Path),
                "복원 실패 후 원본을 덮어씀");
            Require(Directory.GetFiles(Path.GetDirectoryName(store.Path), "*.invalid-*").Length == 1,
                "실패 후보의 진단 사본이 없음");
        }

        private static void WriteEnvelope(string path, PlayerSaveDto data)
        {
            string payload = JsonUtility.ToJson(data);
            if (data.SchemaVersion == 1)
            {
                payload = payload.Replace("\"Choosing\":false,", "").Replace("\"Choosing\":true,", "");
            }
            string hash;
            using (SHA256 algorithm = SHA256.Create())
            {
                hash = BitConverter.ToString(algorithm.ComputeHash(Encoding.UTF8.GetBytes(payload)))
                    .Replace("-", "").ToLowerInvariant();
            }
            File.WriteAllText(path, JsonUtility.ToJson(new Envelope { Payload = payload, Hash = hash }),
                new UTF8Encoding(false));
        }

        private static void Check(Report report, string name, Action test)
        {
            try
            {
                test();
                report.Passed.Add(name);
            }
            catch (Exception exception)
            {
                report.Failed.Add(name + ": " + exception);
            }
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
#endif
