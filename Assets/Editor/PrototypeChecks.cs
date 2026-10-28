#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MallowSpellpack.Editor
{
    // 메뉴에서 재실행하거나 격리한 프로젝트의 -executeMethod로 실행한다.
    [InitializeOnLoad]
    public static class PrototypeChecks
    {
        const string Pending = "MallowPrototypeChecks.Pending";
        const string Batch = "MallowPrototypeChecks.Batch";
        static readonly List<string> results = new List<string>();
        static readonly List<string> errors = new List<string>();
        static double deadline;
        static bool finishing;
        static PrototypeChecks()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorApplication.update += Watch;
            Application.logMessageReceived += OnLog;
            if (SessionState.GetBool(Pending, false)) deadline = EditorApplication.timeSinceStartup + 90;
        }
        [MenuItem("Mallow/검증/프로토타입 실행 검사")]
        public static void RunFromMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Play Mode를 종료한 뒤 검사를 실행해줘."); return; }
            if (EditorSceneManager.GetActiveScene().isDirty)
            {
                Debug.LogWarning("씬 변경을 저장한 뒤 검사를 실행해줘."); return;
            }
            Begin(false);
        }
        public static void RunBatch() { Begin(true); }
        static void Begin(bool batch)
        {
            results.Clear(); errors.Clear(); finishing = false;
            SessionState.SetBool(Batch, batch); SessionState.SetBool(Pending, true);
            deadline = EditorApplication.timeSinceStartup + 90;
            try
            {
                ModelChecks();
                EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
                EditorApplication.isPlaying = true;
            }
            catch (Exception exception) { Finish(false, exception.ToString()); }
        }
        static void Watch()
        {
            if (SessionState.GetBool(Pending, false) && !finishing && EditorApplication.timeSinceStartup > deadline)
                Finish(false, "Play Mode 검사 제한시간 초과");
        }
        static void OnLog(string condition, string stack, LogType type)
        {
            if (!SessionState.GetBool(Pending, false) || finishing) return;
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                errors.Add(condition + "\n" + stack);
        }
        static void OnPlayMode(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Pending, false) || finishing) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                var world = UnityEngine.Object.FindAnyObjectByType<MallowPrototype>();
                if (world == null) { Finish(false, "씬에서 프로토타입을 찾지 못함"); return; }
                world.StartCoroutine(Guard(Smoke(world)));
            }
        }
        static IEnumerator Guard(IEnumerator routine)
        {
            while (true)
            {
                object current;
                try
                {
                    if (!routine.MoveNext()) break;
                    current = routine.Current;
                }
                catch (Exception exception) { Finish(false, exception.ToString()); yield break; }
                yield return current;
            }
            Finish(errors.Count == 0, string.Join("\n", errors));
        }
        static void Require(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
            results.Add(description);
        }
        static void ModelChecks()
        {
            var bonus = new ElementValues { water = .5f };
            var resist = new ElementValues { water = .2f };
            Require(CombatRules.Damage(20, 2, Element.Water, bonus, resist) == 48, "속성 보너스와 저항 적용: 20×2×1.5×0.8=48");
            Require(CombatRules.Damage(20, 2, Element.Fire, bonus, resist) == 40, "다른 속성에는 물 보너스/저항 미적용");
            Require(CombatRules.Damage(0, 2, Element.Water, bonus, resist) == 0, "공격력 0 피해 없음");
            Require(CombatRules.Damage(2, 1, Element.Neutral, bonus, resist, 100) == 1, "방어 후 최소 피해 1");
            var inventory = new EquipmentInventory(1);
            inventory.Add(new EquipmentItem("장비 A", 5, 20, 3, Element.Water, .2f));
            inventory.Add(new EquipmentItem("장비 B", 9, 0, 0));
            Require(inventory.Toggle(0) && !inventory.Toggle(1), "장비 배치 한도 초과 거부");
            inventory.Stats(out int attack, out int health, out int defense, out ElementValues value);
            Require(attack == 5 && health == 20 && defense == 3 && Mathf.Approximately(value.water, .2f), "장착 스탯과 속성 합산");
            Require(inventory.Toggle(0), "장비 해제 성공");
            inventory.Stats(out attack, out health, out defense, out value);
            Require(attack == 0 && health == 0 && defense == 0 && value.water == 0, "해제 후 스탯과 속성 보너스 완전 복원");
            Require(!inventory.Toggle(-1) && !inventory.Toggle(4), "잘못된 인벤토리 인덱스 거부");
        }
        static IEnumerator Smoke(MallowPrototype world)
        {
            // 도메인 재로드 시 사라지는 편집 모드 결과를 Play Mode에서도 다시 기록한다.
            ModelChecks();
            yield return null;
            Require(world.Player != null && world.Enemies.Count >= 6, "씬 부트스트랩과 초기 사방 적 생성");
            Require(UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include).Length >= 9, "스킬·인벤토리·장비 배치 UI 생성");
            Require(UnityEngine.EventSystems.EventSystem.current != null, "UI 입력 EventSystem 생성");
            Vector2 start = world.Player.transform.position;
            yield return new WaitForSeconds(.5f);
            Require(Vector2.Distance(start, world.Player.transform.position) > .01f, "플레이어 AI 자동 이동");
            world.SpawnInterval = 10000;
            foreach (SlimeEnemy enemy in world.Enemies) if (enemy != null) enemy.gameObject.SetActive(false);
            // 기존 적은 멀리 배치하고 정지시켜 각 스킬의 적중을 분리한다.
            foreach (SlimeEnemy enemy in world.Enemies)
            {
                if (enemy == null) continue;
                enemy.transform.position = new Vector3(40, 40, 0); enemy.Speed = 0;
            }
            world.EnemyHealth = 20;
            var target = world.SpawnEnemy((Vector2)world.Player.transform.position + Vector2.up * 2, Element.Water);
            target.Speed = 0;
            world.Player.MoveSpeed = 0;
            yield return null;
            int targetHp = target.Health;
            Require(world.CastForward() && !world.CastForward(), "방향 스킬 수동 발동과 쿨다운 중복 차단");
            yield return new WaitForSeconds(.3f);
            Require(target == null || target.Health < targetHp, "방향 투사체 실제 적중");
            var areaTarget = world.SpawnEnemy(world.Player.transform.position + Vector3.right * 2, Element.Fire);
            areaTarget.Speed = 0;
            int killsBefore = world.Kills;
            Require(world.BeginAreaTargeting(), "지역 지정 모드 진입");
            Require(world.AreaRemaining == 0, "지역 선택만으로 쿨다운 소비하지 않음");
            Require(world.CastArea(areaTarget.transform.position), "선택한 지역에 스킬 발동");
            Require(world.Kills == killsBefore + 1 && !world.AreaTargeting, "지역 피해 처치와 선택 모드 종료");
            Require(!world.CastArea(Vector2.zero), "재선택 없는 지역 스킬 중복 실행 거부");
            var contact = world.SpawnEnemy(world.Player.transform.position, Element.Wind); contact.Speed = 0;
            int hp = world.Player.Health;
            yield return new WaitForSeconds(.05f);
            Require(world.Player.Health < hp, "적 접촉 시 플레이어 피해");
            contact.transform.position = new Vector3(40, 40, 0);
            world.ToggleEquipment(0); world.ToggleEquipment(1);
            int attackBefore = world.Player.Attack;
            int goldBefore = world.Gold, xpBefore = world.Experience, countBefore = world.Kills;
            yield return new WaitForSeconds(.7f);
            world.Player.ReceiveDamage(100000, world);
            Require(world.Player.Revivals > 0 && world.Player.Health == world.Player.MaxHealth, "HP 0 시 즉시 최대 체력 회복");
            Require(world.Gold == goldBefore && world.Experience == xpBefore && world.Kills == countBefore && world.Player.Attack == attackBefore
                && world.Inventory.IsEquipped(0), "사망 후 자원·처치·장비·능력치 유지");
            world.ToggleEquipment(0); world.ToggleEquipment(1);
            Require(world.Player.Attack == world.Player.BaseAttack && world.Player.MaxHealth == world.Player.BaseHealth, "실행 중 장비 해제 후 기본 스탯 복원");
            var hud = world.GetComponent<PrototypeHud>(); hud.ToggleInventory();
            yield return null;
            Require(world.InventoryOpen && !world.CastForward() && !world.BeginAreaTargeting(), "인벤토리 표시와 뒤쪽 스킬 입력 차단");
            hud.ToggleInventory();
            // 화면 확인용으로 전투 장면을 복원한다.
            for (int i = 0; i < 8; i++) world.SpawnEnemy(new Vector2(UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(-5f, 5f)), (Element)(i % 4 + 1));
            world.Player.MoveSpeed = 2.5f;
            yield return new WaitForSeconds(.2f);
            Directory.CreateDirectory("Temp/PrototypeChecks");
            ScreenCapture.CaptureScreenshot("Temp/PrototypeChecks/Battle.png");
            yield return new WaitForSeconds(.3f);
        }
        static void Finish(bool success, string detail)
        {
            finishing = true;
            Directory.CreateDirectory("Temp/PrototypeChecks");
            File.WriteAllText("Temp/PrototypeChecks/Results.txt", (success ? "PASS" : "FAIL") + "\n"
                + string.Join("\n", results) + "\n" + detail);
            SessionState.SetBool(Pending, false);
            bool batch = SessionState.GetBool(Batch, false);
            if (success) Debug.Log("MALLOW_PROTOTYPE_CHECKS_PASS\n" + string.Join("\n", results));
            else Debug.LogError("MALLOW_PROTOTYPE_CHECKS_FAIL\n" + detail);
            if (batch) EditorApplication.Exit(success ? 0 : 1);
            else EditorApplication.isPlaying = false;
        }
    }
}
#endif
