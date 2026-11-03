#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace MallowSpellpack.Editor
{
    // 메뉴에서 재실행하거나 격리한 프로젝트의 -executeMethod로 실행한다.
    [InitializeOnLoad]
    public static class PrototypeChecks
    {
        const string Pending = "MallowPrototypeChecks.Pending";
        const string Batch = "MallowPrototypeChecks.Batch";
        const string Background = "MallowPrototypeChecks.Background";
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
        [MenuItem("Mallow/검증/프로토타입 실행 검사 %#F9")]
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
            SessionState.SetBool(Background, Application.runInBackground);
            Application.runInBackground = true;
            SessionState.SetBool(Batch, batch); SessionState.SetBool(Pending, true);
            deadline = EditorApplication.timeSinceStartup + 90;
            try
            {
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
            EnemyModelChecks();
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
            BackpackChecks();
        }
        static void BackpackChecks()
        {
            var bag = new EquipmentInventory();
            int staff = bag.Add(new EquipmentItem(EquipmentCatalog.At(0)));
            int pet = bag.Add(new EquipmentItem(EquipmentCatalog.At(1)));
            int shoes = bag.Add(new EquipmentItem(EquipmentCatalog.At(2)));
            int water = bag.Add(new EquipmentItem(EquipmentCatalog.At(3)));
            int fire = bag.Add(new EquipmentItem(EquipmentCatalog.At(4)));
            Require(bag.Place(staff, 0, 0) && bag.AtCell(0, 1) == staff, "세로 지팡이의 두 칸에 동일 개별 ID 기록");
            Require(!bag.Place(pet, 0, 0) && !bag.Place(staff, 2, 2) && !bag.Place(staff, int.MaxValue, 0)
                && bag.AtCell(0, 0) == staff && bag.AtCell(0, 1) == staff, "겹침·경계·과도한 좌표 거부와 실패 시 원래 배치 보존");
            Require(bag.Place(water, 1, 0) && bag.Place(fire, 1, 1)
                && bag.StoneTarget(water) == staff && bag.StoneTarget(fire) == staff, "두 속성석이 바로 왼쪽의 같은 다칸 지팡이에 부착");
            bag.Stats(out int attack, out int hp, out int defense, out ElementValues bonus);
            Require(attack == 5 && hp == 0 && defense == 0 && Mathf.Approximately(bonus.water, .1f)
                && Mathf.Approximately(bonus.fire, .1f), "속성석 독립 스탯 없이 공격 출처 지팡이의 물·불 부착만 반영");
            int secondWater = bag.Add(new EquipmentItem(EquipmentCatalog.At(3)));
            Require(bag.Remove(fire) && bag.Place(secondWater, 1, 1), "같은 속성석을 다른 접촉 칸에 배치");
            bag.Stats(out _, out _, out _, out bonus);
            Require(Mathf.Approximately(bonus.water, .2f) && bonus.fire == 0, "같은 대상의 물 효과는 속성석당 1회 합산");
            bag.Remove(secondWater);
            int version = bag.Version;
            bag.Stats(out _, out _, out _, out _);
            Require(bag.Version == version && bag.AttackSourceId == staff, "조회로 배치 버전이나 공격 출처를 변경하지 않음");
            Require(bag.Remove(staff) && bag.StoneTarget(water) == 0, "대상 제거 시 속성석 연결 해제");
            bag.Stats(out attack, out _, out _, out bonus);
            Require(attack == 0 && bonus.water == 0 && bonus.fire == 0, "속성석만 배치하면 전역 공격 효과 없음");
            Require(bag.Remove(water) && bag.Remove(fire) && bag.Place(shoes, 0, 0) && bag.Place(water, 2, 0), "가로 신발 오른쪽 속성석 배치");
            bag.Stats(out _, out _, out defense, out bonus);
            Require(bag.StoneTarget(water) == shoes && Mathf.Approximately(bag.Attachment(shoes).water, .1f)
                && defense == 3 && bonus.water == 0, "신발 부착 정보를 지팡이 공격 보너스로 전파하지 않음");
            Require(bag.Remove(shoes) && bag.Remove(water) && bag.Place(pet, 0, 0) && bag.Place(water, 2, 0)
                && bag.StoneTarget(water) == 0, "2×2 펫은 공간을 차지하지만 속성석 대상에서 제외");
            bag.Stats(out attack, out hp, out defense, out bonus);
            Require(attack == 0 && hp == 0 && defense == 0 && bonus.water == 0, "효과 미정인 펫에 장비 스탯을 부여하지 않음");
            Require(bag.Remove(pet) && bag.Place(fire, 1, 0) && bag.StoneTarget(water) == 0, "속성석끼리 효과를 전파하지 않음");
            int duplicate = bag.Add(new EquipmentItem(EquipmentCatalog.At(0)));
            Require(duplicate != staff && bag.Find(duplicate).Definition == bag.Find(staff).Definition, "중복 종류도 개별 ID로 보존하고 종류 정의만 공유");
            var sources = new EquipmentInventory();
            int firstStaff = sources.Add(new EquipmentItem(EquipmentCatalog.At(0)));
            int secondStaff = sources.Add(new EquipmentItem(EquipmentCatalog.At(0)));
            int sourceStone = sources.Add(new EquipmentItem(EquipmentCatalog.At(3)));
            Require(sources.Place(firstStaff, 0, 0) && sources.Place(secondStaff, 1, 0)
                && sources.Place(sourceStone, 2, 0), "복수 지팡이의 대상별 부착 배치");
            sources.Stats(out _, out _, out _, out bonus);
            Require(sources.AttackSourceId == firstStaff && bonus.water == 0
                && Mathf.Approximately(sources.Attachment(secondStaff).water, .1f), "다른 지팡이 부착을 현재 공격 출처로 전파하지 않음");
            sources.Remove(firstStaff);
            sources.Stats(out _, out _, out _, out bonus);
            Require(sources.AttackSourceId == secondStaff && Mathf.Approximately(bonus.water, .1f), "공격 출처 변경 시 새 지팡이 부착 적용");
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
            world.EnemyHealth = 1000;
            world.Player.MoveSpeed = 0;
            var autoTarget = world.SpawnEnemy(world.Player.transform.position + Vector3.right * 2, Element.Water);
            autoTarget.Speed = 0;
            yield return new WaitForSeconds(1.2f);
            Require(autoTarget.HitCount > 0 && autoTarget.Health < autoTarget.MaxHealth,
                $"실제 프레임에서 적 감지·자동 Bullet 발사·피해 연결 (HP {autoTarget.Health}, 발사 생성 {world.CreatedBulletCount}, 활성 {world.ActiveBulletCount}, 플레이어 {world.Player.transform.position}, 적 {autoTarget.transform.position})");
            world.EnemyHealth = 32;
            BattleChecks(world);
            world.EnemyHealth = 100000;
            world.SpawnInterval = .1f;
            for (int i = 0; i < 40; i++) world.SpawnFromEdge();
            foreach (SlimeEnemy enemy in world.Enemies) enemy.Speed = 0;
            yield return new WaitForSeconds(.4f);
            Require(world.Enemies.Count == 40 && UnityEngine.Object.FindObjectsByType<SlimeEnemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length == 40,
                "실제 자동 생성 루프에서도 활성 적 40마리 유지");
            world.Enemies[0].TakeDamage(1000000, world);
            // 간격을 줄이기 전에 시작된 기존 생성 타이머(최대 1.2초)도 기다린다.
            yield return new WaitForSeconds(1.3f);
            Require(world.Enemies.Count == 40 && UnityEngine.Object.FindObjectsByType<SlimeEnemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length == 40,
                "실제 프레임에서 처치 후 자동 보충과 40마리 상한 유지");
            world.SpawnInterval = 10000;
            foreach (SlimeEnemy enemy in world.Enemies) if (enemy != null) enemy.gameObject.SetActive(false);
            // 기존 적은 멀리 배치하고 정지시켜 각 스킬의 적중을 분리한다.
            foreach (SlimeEnemy enemy in world.Enemies)
            {
                if (enemy == null) continue;
                enemy.transform.position = new Vector3(40, 40, 0); enemy.Speed = 0;
            }
            world.EnemyHealth = 20;
            world.enabled = false;
            foreach (SpellBolt bolt in UnityEngine.Object.FindObjectsByType<SpellBolt>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                bolt.Tick(100);
            Vector2 oldFacing = world.Player.Facing;
            Vector2 aimDirection = new Vector2(-oldFacing.y, oldFacing.x);
            var target = world.SpawnEnemy((Vector2)world.Player.transform.position + aimDirection * 2, Element.Water);
            target.Speed = 0;
            world.Player.MoveSpeed = 0;
            int targetHp = target.Health;
            var boltButton = world.transform.Find("PrototypeHUD/PortraitHUD/ForwardSkill").GetComponent<Button>();
            SpriteRenderer aimLine = world.transform.Find("PrototypeRuntime/BoltAimLine").GetComponent<SpriteRenderer>();
            int activeBefore = world.ActiveBulletCount;
            boltButton.onClick.Invoke();
            Require(world.BoltTargeting && world.BoltRemaining == 0 && world.ActiveBulletCount == activeBefore,
                "물방울 UI 버튼은 즉시 발사·쿨다운 없이 조준 시작");
            Require(aimLine.gameObject.activeSelf && aimLine.color.r > .9f && aimLine.color.g < .2f && aimLine.color.a == 1,
                "물방울 조준 중 불투명 빨간 실선 표시");
            Require(world.BeginBoltTargeting() && !world.BoltTargeting && !aimLine.gameObject.activeSelf && world.BoltRemaining == 0,
                "물방울 버튼 재선택은 발사 없이 조준 취소");
            world.BeginBoltTargeting();
            Require(world.BeginAreaTargeting() && world.AreaTargeting && !world.BoltTargeting && !aimLine.gameObject.activeSelf,
                "물방울에서 장판으로 전환하면 빨간 실선 해제");
            Require(world.BeginBoltTargeting() && world.BoltTargeting && !world.AreaTargeting,
                "장판에서 물방울로 전환하면 지역 미리보기 해제");
            Require(!world.CastBolt(world.Player.transform.position) && world.BoltTargeting && world.BoltRemaining == 0,
                "방향을 정할 수 없는 플레이어 중심 입력은 발사 거부");
            Vector2 outside = new Vector2(world.BattleCamera.pixelRect.xMin - 1, world.BattleCamera.pixelRect.center.y);
            Vector2 buttonPoint = RectTransformUtility.WorldToScreenPoint(null, boltButton.transform.position);
            Require(!world.AimAtScreenPoint(outside, true) && !world.AimAtScreenPoint(buttonPoint, true)
                && world.BoltTargeting && world.BoltRemaining == 0, "전투 화면 밖과 UI 위 입력으로 물방울 발사하지 않음");
            world.Player.transform.position += (Vector3)(oldFacing * .2f);
            Vector2 aimPoint = target.transform.position;
            Vector2 aimScreen = world.BattleCamera.WorldToScreenPoint(aimPoint);
            Require(world.AimAtScreenPoint(aimScreen, false) && world.ActiveBulletCount == activeBefore && world.BoltRemaining == 0,
                "포인터 방향 미리보기만으로 발사·쿨다운 소비 없음");
            Vector2 offset = aimPoint - (Vector2)world.Player.transform.position;
            Require(Vector2.Distance(aimLine.transform.position, (Vector2)world.Player.transform.position + offset * .5f) < .01f
                && Vector2.Dot(aimLine.transform.right, offset.normalized) > .999f
                && Mathf.Abs(aimLine.transform.localScale.x - offset.magnitude) < .01f,
                "플레이어 이동 후에도 빨간 실선이 플레이어에서 지정 방향으로 연결");
            Directory.CreateDirectory("Temp/PrototypeChecks");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot("Temp/PrototypeChecks/BoltAiming.png");
            yield return new WaitForSeconds(.1f);
            Require(world.AimAtScreenPoint(aimScreen, true) && !world.BoltTargeting && !aimLine.gameObject.activeSelf
                && world.ActiveBulletCount == activeBefore + 1 && world.BoltRemaining > 0,
                "방향 확정 시 물방울 1회 발사·실선 해제·쿨다운 시작");
            Require(!world.CastBolt(aimPoint) && !world.BeginBoltTargeting(), "발사 직후 중복 실행과 쿨다운 중 재조준 차단");
            yield return new WaitForSeconds(.3f);
            Require(target == null || target.Health < targetHp, "캐릭터가 바라보던 방향과 다른 지정 방향으로 물방울 실제 적중");
            world.enabled = true;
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
            int stageBeforeDeath = world.Stage;
            yield return new WaitForSeconds(.7f);
            world.Player.ReceiveDamage(100000, world);
            Require(world.Player.Revivals > 0 && world.Player.Health == world.Player.MaxHealth, "HP 0 시 즉시 최대 체력 회복");
            Require(world.Gold == goldBefore && world.Experience == xpBefore && world.Kills == countBefore && world.Player.Attack == attackBefore
                && world.Inventory.IsEquipped(0), "사망 후 자원·처치·장비·능력치 유지");
            yield return null; // 적 순회 밖에서 예약된 스테이지 재시작을 적용한다.
            Require(world.Stage == stageBeforeDeath && world.Phase == BattlePhase.Farming
                && world.ProgressKills == 0 && world.Player.Health == world.Player.MaxHealth
                && (contact == null || !contact.gameObject.activeSelf), "일반 전투 사망 후 같은 스테이지·게이지 0·최대 HP·기존 적 정리");
            world.ToggleEquipment(0); world.ToggleEquipment(1);
            Require(world.Player.Attack == world.Player.BaseAttack && world.Player.MaxHealth == world.Player.BaseHealth, "실행 중 장비 해제 후 기본 스탯 복원");
            yield return new WaitForSeconds(world.BoltRemaining + .05f);
            Require(world.BeginBoltTargeting(), "쿨다운 종료 후 물방울 다시 조준 가능");
            var hud = world.GetComponent<PrototypeHud>(); hud.ToggleInventory();
            yield return null;
            Require(world.InventoryOpen && !world.BoltTargeting && !aimLine.gameObject.activeSelf
                && !world.BeginBoltTargeting() && !world.BeginAreaTargeting(), "인벤토리 열면 물방울 조준 취소와 뒤쪽 스킬 입력 차단");
            hud.ToggleInventory();
            var inputChecks = AimInputChecks(world);
            while (inputChecks.MoveNext()) yield return inputChecks.Current;
            var autoChecks = AutomaticSkillChecks(world);
            while (autoChecks.MoveNext()) yield return autoChecks.Current;
            // 화면 확인용으로 전투 장면을 복원한다.
            for (int i = 0; i < 8; i++) world.SpawnEnemy(new Vector2(UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(-5f, 5f)), (Element)(i % 4 + 1));
            world.Player.MoveSpeed = 2.5f;
            world.SpawnInterval = 1.2f;
            yield return new WaitForSeconds(.2f);
            Directory.CreateDirectory("Temp/PrototypeChecks");
            ScreenCapture.CaptureScreenshot("Temp/PrototypeChecks/Battle.png");
            yield return new WaitForSeconds(.3f);
        }
        static IEnumerator AimInputChecks(MallowPrototype world)
        {
            foreach (SlimeEnemy enemy in world.Enemies) if (enemy != null) enemy.gameObject.SetActive(false);
            foreach (SpellBolt bolt in UnityEngine.Object.FindObjectsByType<SpellBolt>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                bolt.Tick(100);
            var mouse = InputSystem.AddDevice<Mouse>("MallowAimCheckMouse");
            var keyboard = InputSystem.AddDevice<Keyboard>("MallowAimCheckKeyboard");
            var touch = InputSystem.AddDevice<Touchscreen>("MallowAimCheckTouch");
            try
            {
                Vector2 point = world.BattleCamera.WorldToScreenPoint(world.Player.transform.position + Vector3.up * 2);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit1));
                yield return null;
                Require(world.BoltTargeting && world.BoltRemaining == 0 && world.ActiveBulletCount == 0,
                    "Input System의 1키 입력은 같은 프레임에 발사하지 않고 조준 시작");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null;
                Require(!world.BoltTargeting && world.BoltRemaining == 0, "Input System의 Esc 입력으로 물방울 조준 취소");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                world.BeginBoltTargeting();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Right));
                yield return null;
                Require(!world.BoltTargeting && world.BoltRemaining == 0, "Input System의 우클릭으로 물방울 조준 취소");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                world.BeginBoltTargeting();
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
                yield return null;
                Require(!world.BoltTargeting && world.BoltRemaining > 0 && world.ActiveBulletCount == 1,
                    "Input System의 실제 좌클릭 입력 경로로 물방울 1회 발사");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                yield return new WaitForSeconds(world.BoltRemaining + .05f);
                world.BeginBoltTargeting();
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = point });
                yield return null;
                Require(world.BoltTargeting && world.BoltRemaining == 0 && world.ActiveBulletCount == 0,
                    "터치 시작은 빨간 실선 조준만 수행하고 발사하지 않음");
                Vector2 moved = world.BattleCamera.WorldToScreenPoint(world.Player.transform.position + Vector3.right * 3);
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = moved });
                yield return null;
                Transform line = world.transform.Find("PrototypeRuntime/BoltAimLine");
                Require(world.BoltTargeting && Vector2.Dot(line.right, Vector2.right) > .99f && world.BoltRemaining == 0,
                    "터치 드래그에 따라 빨간 실선 방향 갱신");
                InputSystem.QueueStateEvent(touch, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = moved });
                yield return null;
                Require(!world.BoltTargeting && world.BoltRemaining > 0 && world.ActiveBulletCount == 1,
                    "터치를 떼면 지정 방향으로 물방울 1회 발사");
            }
            finally
            {
                InputSystem.RemoveDevice(touch); InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(mouse);
            }
        }
        static IEnumerator AutomaticSkillChecks(MallowPrototype world)
        {
            foreach (SlimeEnemy enemy in world.Enemies) if (enemy != null) enemy.gameObject.SetActive(false);
            yield return new WaitForSeconds(Mathf.Max(world.BoltRemaining, world.AreaRemaining) + .1f);
            var mouse = InputSystem.AddDevice<Mouse>("MallowAutoCheckMouse");
            var hud = world.GetComponent<PrototypeHud>();
            var boltButton = world.transform.Find("PrototypeHUD/PortraitHUD/ForwardSkill").GetComponent<Button>();
            var areaButton = world.transform.Find("PrototypeHUD/PortraitHUD/AreaSkill").GetComponent<Button>();
            Vector2 boltPoint = RectTransformUtility.WorldToScreenPoint(null, boltButton.transform.position);
            Vector2 areaPoint = RectTransformUtility.WorldToScreenPoint(null, areaButton.transform.position);
            try
            {
                Require(!world.BoltAutomatic && !world.AreaAutomatic, "스킬 자동 사용은 기본 꺼짐");
                world.BeginBoltTargeting();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = boltPoint }.WithButton(MouseButton.Right));
                yield return null;
                Require(world.BoltAutomatic && !world.AreaAutomatic && !world.BoltTargeting && world.BoltRemaining == 0,
                    "버튼 우클릭으로 해당 스킬만 자동 선택·조준 해제, 적이 없으면 쿨다운 대기");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = areaPoint });
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = areaPoint }.WithButton(MouseButton.Right));
                yield return null;
                Require(world.BoltAutomatic && world.AreaAutomatic && world.AreaRemaining == 0,
                    $"두 스킬 독립 자동 선택 및 대상 없는 장판 대기 (물 {world.BoltAutomatic}, 불 {world.AreaAutomatic}, 쿨다운 {world.AreaRemaining}, 입력 {mouse.position.ReadValue()}, 버튼 {areaButton.transform.position})");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = areaPoint });
                world.EnemyHealth = 10000;
                var target = world.SpawnEnemy(world.Player.transform.position + Vector3.right * 2, Element.Fire);
                target.Speed = 0;
                int hp = target.Health;
                yield return new WaitForSeconds(.3f);
                Require(world.BoltRemaining > 0 && world.AreaRemaining > 0 && target.Health < hp,
                    "적 출현 시 자동 물방울·장판 실제 발동과 피해");
                Require(world.transform.Find("PrototypeHUD/PortraitHUD/Automatic_WaterBolt").GetComponentInChildren<Text>().text.Contains("켜짐")
                    && world.transform.Find("PrototypeHUD/PortraitHUD/Automatic_FireArea").GetComponentInChildren<Text>().text.Contains("켜짐"), "두 AUTO 버튼 자동 상태 표시");
                float remaining = world.BoltRemaining;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = boltPoint }.WithButton(MouseButton.Right));
                yield return null;
                Require(!world.BoltAutomatic && world.AreaAutomatic && world.BoltRemaining > 0 && world.BoltRemaining <= remaining,
                    "쿨다운 중 우클릭 해제 가능, 다른 스킬과 기존 쿨다운 유지");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = boltPoint });
                yield return new WaitForSeconds(world.BoltRemaining + .1f);
                Require(world.BoltRemaining == 0, "자동 해제한 물방울은 쿨다운 종료 후 재시전하지 않음");
                world.BeginBoltTargeting();
                yield return new WaitForSeconds(world.AreaRemaining + .1f);
                Require(world.AreaRemaining > 0 && world.BoltTargeting, "장판 반복 자동 시전이 다른 스킬 수동 조준을 취소하지 않음");
                world.CancelTargeting();
                world.ToggleAutomaticSkill(true);
                hud.ToggleInventory();
                remaining = world.AreaRemaining;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = areaPoint }.WithButton(MouseButton.Right));
                yield return null;
                Require(world.AreaAutomatic, "인벤토리 뒤 스킬 버튼 우클릭 차단");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = areaPoint });
                yield return new WaitForSeconds(Mathf.Max(remaining, world.BoltCooldown) + .2f);
                Require(world.BoltRemaining > 0 && world.AreaRemaining > 0, "인벤토리 중에도 두 스킬 쿨다운 후 자동 반복");
                hud.ToggleInventory();
                target.gameObject.SetActive(false);
                yield return new WaitForSeconds(Mathf.Max(world.BoltRemaining, world.AreaRemaining) + .1f);
                Require(world.BoltRemaining == 0 && world.AreaRemaining == 0, "대상이 사라지면 자동 스킬 쿨다운 소비 중단");
                target = world.SpawnEnemy(world.Player.transform.position + Vector3.right * (world.AreaRange + 1), Element.Fire);
                target.Speed = 0;
                yield return null;
                Require(world.AreaRemaining == 0, "사거리 밖 대상에 장판 자동 시전 대기");
                target.gameObject.SetActive(false);
                world.ToggleAutomaticSkill(true); world.ToggleAutomaticSkill(false);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                world.EnemyHealth = 32;
            }
        }
        static void BattleChecks(MallowPrototype world)
        {
            Require(world.BulletPrefab != null && PrefabUtility.IsPartOfPrefabAsset(world.BulletPrefab), "실제 Bullet 프리팹과 씬 참조 연결");
            Require(world.EnemyLimit == 40, "현재 씬의 적 상한 40마리");
            world.enabled = false;
            world.Player.MoveSpeed = 0;
            foreach (SlimeEnemy enemy in world.Enemies) if (enemy != null) enemy.gameObject.SetActive(false);
            foreach (SpellBolt bolt in UnityEngine.Object.FindObjectsByType<SpellBolt>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                bolt.Tick(100);
            int sides = 0;
            for (int i = 0; i < 4; i++)
            {
                SlimeEnemy enemy = world.SpawnFromEdge();
                Vector2 p = enemy.transform.position;
                Rect bounds = world.ArenaBounds;
                if (Mathf.Approximately(p.x, bounds.xMin)) sides |= 1;
                if (Mathf.Approximately(p.x, bounds.xMax)) sides |= 2;
                if (Mathf.Approximately(p.y, bounds.yMin)) sides |= 4;
                if (Mathf.Approximately(p.y, bounds.yMax)) sides |= 8;
            }
            Require(sides == 15, "맵의 네 가장자리에서 생성");
            for (int i = 0; i < 100; i++) world.SpawnFromEdge();
            Require(world.Enemies.Count == 40 && world.SpawnFromEdge() == null, "100회 생성 요청에도 활성 적 최대 40마리");
            world.EnemyLimit = 999;
            Require(world.SpawnEnemy(Vector2.zero, Element.Water) == null, "설정값을 초과해도 40마리 강제 제한");
            world.EnemyLimit = 40;
            world.Enemies[0].TakeDamage(100000, world);
            Require(world.SpawnFromEdge() != null && world.Enemies.Count == 40, "적 처치 후 빈 자리만 보충");
            foreach (SlimeEnemy enemy in world.Enemies) enemy.gameObject.SetActive(false);
            world.EnemyHealth = 1000;
            SlimeEnemy hopper = world.SpawnEnemy(world.Player.transform.position + Vector3.right * 3, Element.Wind);
            float minHeight = float.MaxValue, maxHeight = 0, moved = 0;
            int groundedPauses = 0;
            for (int i = 0; i < 100; i++)
            {
                Vector2 before = hopper.transform.position;
                float previousHeight = hopper.VisualHeight;
                hopper.Tick(world.Player.transform.position, .02f);
                float distance = Vector2.Distance(before, hopper.transform.position);
                moved += distance;
                minHeight = Mathf.Min(minHeight, hopper.VisualHeight); maxHeight = Mathf.Max(maxHeight, hopper.VisualHeight);
                if (previousHeight < .001f && hopper.VisualHeight < .001f && distance < .001f) groundedPauses++;
            }
            Require(maxHeight - minHeight > .3f && moved > .5f && groundedPauses >= 3, "슬라임 상승·착지·지면 대기와 점프 추적 이동");
            hopper.gameObject.SetActive(false);
            SlimeEnemy target = world.SpawnEnemy(world.Player.transform.position + Vector3.right * 2, Element.Water);
            target.Speed = 0;
            int hp = target.Health;
            SpellBolt bullet = world.FireBolt(Vector2.right, Element.Neutral, 1, 0, 100);
            Require(bullet != null && bullet != world.BulletPrefab && !EditorUtility.IsPersistent(bullet), "프리팹 원본을 유지하고 씬에 Bullet 인스턴스 생성");
            bullet.Tick(.04f);
            Require(target.Health < hp && target.HitCount == 1 && !bullet.gameObject.activeSelf, "고속 Bullet 선분 적중·슬라임 피격·적중 후 반환");
            int created = world.CreatedBulletCount;
            bool duplicateVisual = false;
            for (int i = 0; i < 10; i++)
            {
                bullet = world.FireBolt(Vector2.right, Element.Water, 1, 0, 100);
                bullet.Tick(.04f);
                duplicateVisual |= bullet.transform.childCount != 2;
            }
            Require(!duplicateVisual, "10회 재사용 시 Bullet 시각 오브젝트 중복 없음");
            Require(world.CreatedBulletCount == created && target.HitCount == 11, "10회 재사용 시 추가 생성 없이 동일 적 재적중");
            target.gameObject.SetActive(false);
            bullet = world.FireBolt(Vector2.left, Element.Neutral, 1, 0, 9);
            bullet.Tick(10);
            Require(!bullet.gameObject.activeSelf && world.ActiveBulletCount == 0, "빗나간 Bullet 수명 만료와 풀 반환");
            bullet = world.FireBolt(Vector2.left, Element.Neutral, 1, 0, 9);
            bullet.Tick(.1f);
            Require(bullet.gameObject.activeSelf, "재사용 Bullet의 수명 초기화");
            bullet.Tick(10);
            SlimeEnemy far = world.SpawnEnemy(world.Player.transform.position + Vector3.right * 3, Element.Fire);
            SlimeEnemy near = world.SpawnEnemy(world.Player.transform.position + Vector3.right * 1.5f, Element.Water);
            bullet = world.FireBolt(Vector2.right, Element.Neutral, 1, 0, 100);
            bullet.Tick(.04f);
            Require(near.HitCount == 1 && far.HitCount == 0, "비관통 Bullet은 생성 순서와 무관하게 가까운 적부터 판정");
            bullet = world.FireBolt(Vector2.right, Element.Water, 1, 1, 100);
            bullet.Tick(.04f);
            Require(near.HitCount == 2 && far.HitCount == 1, "관통 Bullet은 각 적에 한 번씩 피해");
            near.gameObject.SetActive(false); far.gameObject.SetActive(false);
            SlimeEnemy contact = world.SpawnEnemy(world.Player.transform.position + Vector3.up * 2, Element.Wind);
            Require(!contact.TryContactAttack(world), "일반 적의 기존 접촉 피해 제거");
            contact.transform.position = world.Player.transform.position;
            hp = world.Player.Health;
            EnemyAttackDto leap = System.Array.Find(GameData.Current.EnemyAttacks, item => item.Id == "slime_leap");
            contact.Tick(world.Player.transform.position, leap.Windup + leap.Flight * .5f);
            Require(world.Player.Health == hp && contact.ActionState == EnemyActionState.Airborne && contact.VisualHeight > .8f,
                "공격 준비·높은 도약 중에는 접촉 피해 없음");
            contact.Tick(world.Player.transform.position, leap.Flight * .5f + .001f);
            int expectedDamage = CombatRules.Damage(contact.ContactDamage, 1, contact.Element,
                new ElementValues(), new ElementValues(), world.Player.Defense);
            Require(contact.ContactAttacks == 1 && world.Player.Health == hp - expectedDamage && world.Player.IsHurt,
                "착지 순간 한 번 타격하고 플레이어 피격 반응 연결");
            hp = world.Player.Health;
            contact.Tick(world.Player.transform.position, .01f);
            Require(contact.ContactAttacks == 1 && !contact.TryContactAttack(world)
                && !world.Player.ReceiveDamage(9, world) && world.Player.Health == hp,
                "착지 후딜·피격 보호로 프레임마다 중복 피해 방지");
            contact.gameObject.SetActive(false);
            EnemyVarietyChecks(world);
            world.Player.Tick(world, 1.1f);
            world.EnemyHealth = 32;
            world.enabled = true;
        }

        static void EnemyModelChecks()
        {
            GameTablesDto data = GameData.Current;
            EnemyDefinitionDto basic = System.Array.Find(data.Enemies, item => item.Id == "slime");
            EnemyDefinitionDto swarm = System.Array.Find(data.Enemies, item => item.Id == "swarm_slime");
            EnemyDefinitionDto heavy = System.Array.Find(data.Enemies, item => item.Id == "heavy_slime");
            Require(basic.Experience == 10 && swarm.Experience != basic.Experience && heavy.Experience != basic.Experience,
                "일반 경험치 10·추가 종류별 개별 경험치 데이터");
            EnemyStats normal = data.Stage.Stats(3, data.Enemy.Health, basic);
            EnemyStats legacy = data.Stage.Stats(3, data.Enemy.Health, false);
            Require(normal.Health == legacy.Health && normal.Attack == legacy.Attack && normal.Gold == legacy.Gold
                && normal.Experience == 10, "기본 슬라임 성장식·반올림·보상 유지");
            Require(data.Stage.Stats(30, data.Enemy.Health, heavy).Experience == heavy.Experience,
                "종류별 경험치는 스테이지 성장 배율 없이 유지");
            var invalid = JsonUtility.FromJson<GameTablesDto>(JsonUtility.ToJson(data));
            invalid.EnemySpawns[0].EnemyId = "missing_enemy";
            bool rejected = false;
            try { GameData.Validate(invalid); } catch (System.InvalidOperationException) { rejected = true; }
            Require(rejected, "없는 몬스터 참조를 가진 등장 행 거부");
            invalid = JsonUtility.FromJson<GameTablesDto>(JsonUtility.ToJson(data));
            invalid.EnemyAttacks[0].Flight = 0;
            rejected = false;
            try { GameData.Validate(invalid); } catch (System.InvalidOperationException) { rejected = true; }
            Require(rejected, "0초 도약으로 발생할 상태 반복/나눗셈 오류를 가져오기에서 거부");
        }

        static void EnemyVarietyChecks(MallowPrototype world)
        {
            foreach (SlimeEnemy enemy in world.Enemies) enemy.gameObject.SetActive(false);
            Vector2 start = (Vector2)world.Player.transform.position + Vector2.right * 2;
            SlimeEnemy victim = world.SpawnEnemy(start, Element.Neutral, "heavy_slime");
            // 같은 종류 풀을 모두 대여해 다음 교체가 반드시 victim 자체를 재사용하게 한다.
            for (int i = 1; i < MallowPrototype.MaxEnemies; i++)
                world.SpawnEnemy(new Vector2(100, 100), Element.Neutral, "heavy_slime");
            int childCount = victim.transform.childCount;
            ulong previousId = victim.SpawnId;
            int kills = world.Kills, progress = world.StageKills, xp = world.Experience, gold = world.Gold;
            int reward = victim.ExperienceReward, goldReward = victim.GoldReward;
            SpellBolt orb = world.FireBolt(Vector2.right, Element.Lightning, 100000, int.MaxValue, 10, 1, 20, 1.1f);
            orb.Tick(.1f);
            victim.TakeDamage(int.MaxValue, world);
            Require(world.Kills == kills + 1 && world.StageKills == progress + 1 && world.Experience == xp + reward
                && world.Gold == gold + goldReward, "종류와 무관하게 개체당 처치 1·경험치/골드 1회 지급");
            SlimeEnemy replacement = world.SpawnEnemy(orb.transform.position, Element.Fire, "heavy_slime");
            Require(replacement == victim && replacement.SpawnId != previousId && replacement.Health == replacement.MaxHealth
                && replacement.HitCount == 0 && replacement.ContactAttacks == 0 && replacement.transform.childCount == childCount,
                "풀 재사용 시 새 등장 ID·HP/공격/시각 상태 초기화");
            orb.Tick(.001f);
            Require(replacement.HitCount == 1, "장수 전기 투사체가 재사용된 새 적을 이전 적과 구분해 타격");
            orb.Despawn();
            foreach (SlimeEnemy enemy in world.Enemies) enemy.gameObject.SetActive(false);
            SlimeEnemy miss = world.SpawnEnemy(world.Player.transform.position, Element.Neutral);
            EnemyAttackDto attack = System.Array.Find(GameData.Current.EnemyAttacks, item => item.Id == "slime_leap");
            Vector3 playerStart = world.Player.transform.position;
            miss.Tick(playerStart, attack.Windup + attack.Flight * .5f);
            world.Player.transform.position += Vector3.right * 3;
            miss.Tick(world.Player.transform.position, attack.Flight * .5f + .001f);
            Require(miss.ContactAttacks == 0 && Vector2.Distance(miss.transform.position, playerStart) < .01f,
                "도약 목표 고정·플레이어가 착지 범위를 벗어나면 빗나감");
            world.Player.transform.position = playerStart;
            miss.gameObject.SetActive(false);
            BossLeapChecks(world);
        }

        static void BossLeapChecks(MallowPrototype world)
        {
            world.Player.Tick(world, 1.1f);
            world.Player.RestoreHealth(world.Player.MaxHealth);
            var probe = new GameObject("BossLeapCheck");
            try
            {
                SlimeEnemy boss = probe.AddComponent<SlimeEnemy>();
                EnemyDefinitionDto basic = System.Array.Find(GameData.Current.Enemies, item => item.Id == "slime");
                EnemyAttackDto attack = System.Array.Find(GameData.Current.EnemyAttacks, item => item.Id == basic.AttackId);
                probe.transform.position = world.Player.transform.position;
                boss.Initialize(world, Element.Neutral, 1000, 0, true, 0, 0, null, attack, ulong.MaxValue);
                boss.ContactDamage = 1;
                int hp = world.Player.Health;
                boss.Tick(world.Player.transform.position, attack.Windup + attack.Flight * .5f);
                Require(boss.ActionState == EnemyActionState.Airborne && boss.VisualHeight > .8f
                    && world.Player.Health == hp && !boss.TryContactAttack(world),
                    "보스도 공유 준비/도약 모션·공중 접촉 무피해");
                boss.Tick(world.Player.transform.position, attack.Flight * .5f + .001f);
                Require(boss.ActionState == EnemyActionState.Recovery && boss.ContactAttacks == 1
                    && world.Player.Health == hp - 1 && !boss.TryContactAttack(world),
                    "보스 착지 1회 타격·기존 접촉 피해 중복 없음");
                boss.Tick(world.Player.transform.position, .01f);
                Require(boss.ContactAttacks == 1, "보스 착지 후딜 중 재타격 없음");
            }
            finally
            {
                UnityEngine.Object.Destroy(probe);
            }
        }
        static void Finish(bool success, string detail)
        {
            finishing = true;
            Directory.CreateDirectory("Temp/PrototypeChecks");
            File.WriteAllText("Temp/PrototypeChecks/Results.txt", (success ? "PASS" : "FAIL") + "\n"
                + string.Join("\n", results) + "\n" + detail);
            SessionState.SetBool(Pending, false);
            Application.runInBackground = SessionState.GetBool(Background, false);
            bool batch = SessionState.GetBool(Batch, false);
            if (success) Debug.Log("MALLOW_PROTOTYPE_CHECKS_PASS\n" + string.Join("\n", results));
            else Debug.LogError("MALLOW_PROTOTYPE_CHECKS_FAIL\n" + detail);
            if (batch) EditorApplication.Exit(success ? 0 : 1);
            else EditorApplication.isPlaying = false;
        }
    }
}
#endif
