using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MallowSpellpack
{
    public sealed class MallowPrototype : MonoBehaviour
    {
        [Header("임시 전투 밸런스")]
        [Min(.1f)] public float SpawnInterval = 1.2f;
        public const int MaxEnemies = 40;
        [Range(1, MaxEnemies)] public int EnemyLimit = MaxEnemies;
        [Min(1)] public int EnemyHealth = 32;
        public float EnemySpeed = 1.1f;
        [Header("공용 투사체 프리팹")]
        public SpellBolt BulletPrefab;
        public ElementValues EnemyResistance;
        [Min(.1f)] public float BoltCooldown = 2f;
        [Min(.1f)] public float AreaCooldown = 4f;
        public float BoltPower = 2f, AreaPower = 2.5f, AreaRadius = 1.8f, AreaRange = 7f;
        // 이전 직렬화 값을 보존한다. 실제 배치는 EquipmentInventory의 3×3 공간을 사용한다.
        [HideInInspector] public int EquipmentCapacity = 3;
        [Header("P6 스테이지·보스 임시 밸런스")]
        public StageRules StageBalance = new StageRules();

        public PrototypeVisuals Visuals { get; private set; }
        public EquipmentInventory Inventory { get; private set; }
        public PlayerAgent Player { get; private set; }
        public Camera BattleCamera { get; private set; }
        public IReadOnlyList<SlimeEnemy> Enemies => enemies;
        public int Kills { get; private set; }
        public int Gold { get; private set; }
        public int Experience { get; private set; }
        public int Stage { get; private set; } = 1;
        public int StageKills { get; private set; }
        public int RetryKills { get; private set; }
        public BattlePhase Phase { get; private set; } = BattlePhase.Farming;
        public SlimeEnemy Boss { get; private set; }
        public bool Farming => Phase == BattlePhase.Farming || Phase == BattlePhase.RetryFarming;
        public bool CombatPaused => Phase == BattlePhase.BossIntro || pendingTransition != Transition.None;
        public int ProgressKills => StageKills;
        public int KillGoal => Mathf.Max(1, StageBalance.FirstBossKills);
        public bool AreaTargeting { get; private set; }
        public bool BoltTargeting { get; private set; }
        public bool BoltAutomatic { get; private set; }
        public bool AreaAutomatic { get; private set; }
        public float BoltRemaining => Mathf.Max(0, nextBolt - Time.time);
        public float AreaRemaining => Mathf.Max(0, nextArea - Time.time);
        public string Message { get; private set; }
        public bool InventoryOpen => hud != null && hud.InventoryOpen;
        public Rect ArenaBounds => Rect.MinMaxRect(-5.1f, -6.5f, 5.1f, 7f);
        public int CreatedBulletCount { get; private set; }
        public int ActiveBulletCount => activeBullets.Count;

        enum Transition { None, BossIntro, RestartStage, NextStage }
        Transition pendingTransition;
        readonly List<SlimeEnemy> enemies = new List<SlimeEnemy>();
        readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        readonly Queue<SpellBolt> bulletPool = new Queue<SpellBolt>();
        readonly List<SpellBolt> activeBullets = new List<SpellBolt>();
        PrototypeHud hud;
        SpriteRenderer targetPreview, boltPreview;
        Transform runtimeRoot;
        float spawnTimer, nextBolt, nextArea, messageUntil;
        int spawnSide, targetingStartedFrame;
        Vector2 previewPoint, boltAimPoint;
        int screenWidth, screenHeight;
        float introElapsed, introDuration, normalCameraSize;
        Vector3 normalCameraPosition;

        void Awake()
        {
            if (StageBalance == null) StageBalance = new StageRules();
            Visuals = new PrototypeVisuals();
            runtimeRoot = new GameObject("PrototypeRuntime").transform;
            runtimeRoot.SetParent(transform, false);
            BattleCamera = Camera.main;
            if (BattleCamera == null)
            {
                BattleCamera = new GameObject("BattleCamera", typeof(Camera)).GetComponent<Camera>();
                BattleCamera.tag = "MainCamera";
                BattleCamera.transform.SetParent(runtimeRoot);
            }
            BattleCamera.orthographic = true;
            BattleCamera.orthographicSize = 10f;
            BattleCamera.transform.SetPositionAndRotation(new Vector3(0, 0, -10), Quaternion.identity);
            BattleCamera.clearFlags = CameraClearFlags.SolidColor;
            BattleCamera.backgroundColor = new Color(.88f, .94f, .94f);
            FitViewport();
            BuildFloor();
            Inventory = new EquipmentInventory();
            for (int i = 0; i < EquipmentCatalog.Count; i++) Inventory.Add(new EquipmentItem(EquipmentCatalog.At(i)));
            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(runtimeRoot, false);
            Player = playerObject.AddComponent<PlayerAgent>(); Player.Initialize(this);
            targetPreview = Visuals.Shape("AreaPreview", runtimeRoot, Vector3.zero,
                Vector2.one * (AreaRadius * 2), new Color(1, .45f, .2f, .24f), 5);
            targetPreview.gameObject.SetActive(false);
            boltPreview = Visuals.Shape("BoltAimLine", runtimeRoot, Vector3.zero,
                new Vector2(1, .065f), new Color(1f, .08f, .08f), 26, false);
            boltPreview.gameObject.SetActive(false);
            hud = gameObject.AddComponent<PrototypeHud>(); hud.Initialize(this);
            SpawnInitialEnemies();
            Notify("스킬 좌클릭: 수동 조준 · 우클릭: 자동 사용 켜기/끄기");
        }

        void FitViewport()
        {
            screenWidth = Screen.width; screenHeight = Screen.height;
            float aspect = (float)Mathf.Max(1, screenWidth) / Mathf.Max(1, screenHeight);
            const float target = 9f / 16f;
            BattleCamera.rect = aspect > target
                ? new Rect((1f - target / aspect) / 2f, 0, target / aspect, 1)
                : new Rect(0, (1f - aspect / target) / 2f, 1, aspect / target);
        }

        void BuildFloor()
        {
            for (int y = -8; y <= 8; y++)
                for (int x = -5; x <= 5; x++)
                    Visuals.Shape("Ground", runtimeRoot, new Vector3(x, y, 0), new Vector2(.97f, .97f),
                        (x + y) % 2 == 0 ? new Color(.82f, .91f, .87f) : new Color(.85f, .93f, .89f), -10, false);
            Rect bounds = ArenaBounds;
            Color border = new Color(.38f, .64f, .52f);
            foreach (float x in new[] { bounds.xMin, bounds.xMax })
                Visuals.Shape("ArenaEdge", runtimeRoot, new Vector2(x, bounds.center.y), new Vector2(.06f, bounds.height), border, -9, false);
            foreach (float y in new[] { bounds.yMin, bounds.yMax })
                Visuals.Shape("ArenaEdge", runtimeRoot, new Vector2(bounds.center.x, y), new Vector2(bounds.width, .06f), border, -9, false);
        }

        void Update()
        {
            if (screenWidth != Screen.width || screenHeight != Screen.height) FitViewport();
            if (Time.unscaledTime > messageUntil) Message = "";
            float delta = Time.deltaTime;
            bool transitioned = ApplyPendingTransition();
            if (Phase == BattlePhase.BossIntro) { TickBossIntro(delta); return; }
            if (transitioned) return;
            enemies.RemoveAll(enemy => enemy == null || !enemy.Alive);
            Player.Tick(this, delta);
            foreach (SlimeEnemy enemy in enemies)
            {
                if (CombatPaused) break;
                enemy.Tick(Player.transform.position, delta);
                enemy.TryContactAttack(this);
            }
            if (ApplyPendingTransition()) return;
            spawnTimer -= delta;
            if (Farming && spawnTimer <= 0 && enemies.Count < EnemyLimit)
            {
                spawnTimer = Mathf.Max(.1f, SpawnInterval); SpawnFromEdge();
            }
            HandleInput();
            TickAutomaticSkills();
            if (ApplyPendingTransition()) return;
            if (BoltTargeting) RefreshBoltPreview();
        }

        void HandleInput()
        {
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame
                && hud.TryToggleAutomaticSkill(Mouse.current.position.ReadValue())) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame) CancelTargeting();
                if (!InventoryOpen && keyboard.digit1Key.wasPressedThisFrame) BeginBoltTargeting();
                if (!InventoryOpen && keyboard.digit2Key.wasPressedThisFrame) BeginAreaTargeting();
            }
            if ((!AreaTargeting && !BoltTargeting) || InventoryOpen) return;
            Vector2 screenPoint;
            bool pressed;
            if (Touchscreen.current != null && (Touchscreen.current.primaryTouch.press.isPressed
                || Touchscreen.current.primaryTouch.press.wasReleasedThisFrame))
            {
                screenPoint = Touchscreen.current.primaryTouch.position.ReadValue();
                // 물방울은 두 번째 터치를 누른 채 방향을 조정하고 떼면 발사한다.
                pressed = BoltTargeting ? Touchscreen.current.primaryTouch.press.wasReleasedThisFrame
                    : Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
            }
            else if (Mouse.current != null)
            {
                screenPoint = Mouse.current.position.ReadValue();
                pressed = Mouse.current.leftButton.wasPressedThisFrame;
                if (Mouse.current.rightButton.wasPressedThisFrame) { CancelTargeting(); return; }
            }
            else return;
            // 스킬 선택 입력이 같은 프레임에 발사 입력으로 사용되지 않게 한다.
            if (Time.frameCount == targetingStartedFrame) return;
            AimAtScreenPoint(screenPoint, pressed);
        }

        public bool AimAtScreenPoint(Vector2 screenPoint, bool confirm)
        {
            if (CombatPaused || (!BoltTargeting && !AreaTargeting) || InventoryOpen
                || !BattleCamera.pixelRect.Contains(screenPoint) || PointerOverUi(screenPoint)) return false;
            Vector2 worldPoint = BattleCamera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, 10));
            if (BoltTargeting)
            {
                boltAimPoint = worldPoint;
                RefreshBoltPreview();
                return !confirm || CastBolt(worldPoint);
            }
            previewPoint = ClampAreaPoint(worldPoint);
            targetPreview.transform.position = previewPoint;
            return !confirm || CastArea(previewPoint);
        }

        void RefreshBoltPreview()
        {
            Vector2 origin = Player.transform.position;
            Vector2 offset = boltAimPoint - origin;
            boltPreview.transform.position = origin + offset * .5f;
            boltPreview.transform.localScale = new Vector3(offset.magnitude, .065f, 1);
            boltPreview.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg);
        }

        bool PointerOverUi(Vector2 point)
        {
            if (EventSystem.current == null) return false;
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, uiHits);
            return uiHits.Count > 0;
        }

        public Vector2 ClampToArena(Vector2 point) => new Vector2(
            Mathf.Clamp(point.x, ArenaBounds.xMin + Player.Radius, ArenaBounds.xMax - Player.Radius),
            Mathf.Clamp(point.y, ArenaBounds.yMin + Player.Radius, ArenaBounds.yMax - Player.Radius));
        public Vector2 ClampAreaPoint(Vector2 point)
        {
            Vector2 offset = point - (Vector2)Player.transform.position;
            return ClampToArena((Vector2)Player.transform.position + Vector2.ClampMagnitude(offset, AreaRange));
        }
        public SlimeEnemy NearestEnemy(Vector2 origin)
        {
            if (CombatPaused) return null;
            SlimeEnemy nearest = null; float distance = float.MaxValue;
            foreach (SlimeEnemy enemy in enemies)
            {
                if (enemy == null || !enemy.Alive) continue;
                float square = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
                if (square < distance) { nearest = enemy; distance = square; }
            }
            return nearest;
        }
        public SlimeEnemy SpawnFromEdge()
        {
            if (!Farming || CombatPaused) return null;
            // 네 변을 번갈아 사용해서 초반에도 사방 출현을 확인할 수 있다.
            Vector2 point;
            switch (spawnSide++ % 4)
            {
                case 0: point = new Vector2(ArenaBounds.xMin, Random.Range(ArenaBounds.yMin, ArenaBounds.yMax)); break;
                case 1: point = new Vector2(ArenaBounds.xMax, Random.Range(ArenaBounds.yMin, ArenaBounds.yMax)); break;
                case 2: point = new Vector2(Random.Range(ArenaBounds.xMin, ArenaBounds.xMax), ArenaBounds.yMax); break;
                default: point = new Vector2(Random.Range(ArenaBounds.xMin, ArenaBounds.xMax), ArenaBounds.yMin); break;
            }
            return SpawnEnemy(point, (Element)Random.Range(1, 5));
        }
        public SlimeEnemy SpawnEnemy(Vector2 point, Element element)
        {
            if (!Farming || CombatPaused) return null;
            enemies.RemoveAll(enemy => enemy == null || !enemy.Alive);
            if (enemies.Count >= Mathf.Clamp(EnemyLimit, 1, MaxEnemies)) return null;
            return CreateEnemy(point, element, false);
        }
        SlimeEnemy CreateEnemy(Vector2 point, Element element, bool boss)
        {
            EnemyStats stats = StageBalance.Stats(Stage, EnemyHealth, boss);
            var go = new GameObject(boss ? "BossSlime" : "Slime_" + element);
            go.transform.SetParent(runtimeRoot, false); go.transform.position = point;
            var enemy = go.AddComponent<SlimeEnemy>();
            enemy.Initialize(this, element, stats.Health, EnemySpeed, boss, stats.Gold, stats.Experience);
            enemy.ContactDamage = stats.Attack;
            enemy.Resistance = EnemyResistance;
            enemies.Add(enemy); return enemy;
        }
        public SpellBolt FireBolt(Vector2 direction, Element element, float power, int pierces, float speed)
        {
            if (CombatPaused) return null;
            if (BulletPrefab == null) { Debug.LogError("Bullet 프리팹 연결이 필요합니다.", this); return null; }
            SpellBolt bullet = null;
            while (bulletPool.Count > 0 && bullet == null) bullet = bulletPool.Dequeue();
            if (bullet == null) { bullet = Instantiate(BulletPrefab, runtimeRoot); CreatedBulletCount++; }
            bullet.transform.position = Player.transform.position + (Vector3)(direction.normalized * .5f);
            bullet.Initialize(this, direction, element, power, pierces, speed);
            bullet.gameObject.SetActive(true);
            activeBullets.Add(bullet);
            return bullet;
        }
        public void RecycleBullet(SpellBolt bullet)
        {
            if (!activeBullets.Remove(bullet)) return;
            bullet.gameObject.SetActive(false);
            bulletPool.Enqueue(bullet);
        }
        public bool BeginBoltTargeting()
        {
            if (CombatPaused || InventoryOpen || BoltRemaining > 0) return false;
            if (BoltTargeting) { CancelTargeting(); return true; }
            CancelTargeting(); BoltTargeting = true;
            targetingStartedFrame = Time.frameCount;
            boltAimPoint = (Vector2)Player.transform.position + Player.Facing * 3;
            RefreshBoltPreview(); boltPreview.gameObject.SetActive(true);
            Notify("물방울 · 빨간 실선으로 조준 후 클릭 / 터치는 드래그 후 떼어 발사"); return true;
        }
        public bool CastBolt(Vector2 point)
        {
            if (CombatPaused || !BoltTargeting || InventoryOpen || BoltRemaining > 0) return false;
            if (!FireSkillBolt(point)) return false;
            CancelTargeting();
            Notify("물방울 · 지정한 방향으로 발사"); return true;
        }
        bool FireSkillBolt(Vector2 point)
        {
            Vector2 direction = point - (Vector2)Player.transform.position;
            if (direction.sqrMagnitude < .04f) return false;
            if (FireBolt(direction.normalized, Element.Water, BoltPower, 2, 11f) == null) return false;
            nextBolt = Time.time + BoltCooldown; return true;
        }
        public bool BeginAreaTargeting()
        {
            if (CombatPaused || InventoryOpen || AreaRemaining > 0) return false;
            if (AreaTargeting) { CancelTargeting(); return true; }
            CancelTargeting(); targetingStartedFrame = Time.frameCount;
            AreaTargeting = true;
            previewPoint = ClampAreaPoint((Vector2)Player.transform.position + Player.Facing * 2.5f);
            targetPreview.transform.position = previewPoint;
            targetPreview.gameObject.SetActive(true);
            Notify("불꽃 장판 · 전투 화면에서 시전 위치 선택 / 다시 누르면 취소"); return true;
        }
        public bool CastArea(Vector2 point)
        {
            if (CombatPaused || !AreaTargeting || InventoryOpen || AreaRemaining > 0) return false;
            FireSkillArea(point); CancelTargeting();
            Notify("불꽃 장판 · 지정 범위 피해"); return true;
        }
        void FireSkillArea(Vector2 point)
        {
            Vector2 center = ClampAreaPoint(point);
            nextArea = Time.time + AreaCooldown;
            foreach (SlimeEnemy enemy in enemies)
                if (enemy != null && enemy.Alive && Vector2.Distance(enemy.transform.position, center) <= AreaRadius + enemy.Radius)
                    enemy.TakeDamage(CombatRules.Damage(Player.Attack, AreaPower, Element.Fire,
                        Player.Bonus, enemy.Resistance), this);
            FlashAt(center, AreaRadius, new Color(1f, .4f, .12f, .6f), .55f);
        }
        public void ToggleAutomaticSkill(bool bolt)
        {
            if (CombatPaused || InventoryOpen) return;
            if (bolt) { BoltAutomatic = !BoltAutomatic; if (BoltTargeting) CancelTargeting(); }
            else { AreaAutomatic = !AreaAutomatic; if (AreaTargeting) CancelTargeting(); }
            bool automatic = bolt ? BoltAutomatic : AreaAutomatic;
            Notify((bolt ? "물방울" : "불꽃 장판") + (automatic ? " · 자동 사용 켜짐" : " · 자동 사용 꺼짐"));
        }
        void TickAutomaticSkills()
        {
            if (CombatPaused || Time.deltaTime <= 0 || (!BoltAutomatic && !AreaAutomatic)) return;
            SlimeEnemy target = NearestEnemy(Player.transform.position);
            if (target == null) return;
            Vector2 point = target.transform.position;
            if (BoltAutomatic && !BoltTargeting && BoltRemaining <= 0) FireSkillBolt(point);
            // 지역 지정 사거리 안에 적이 들어올 때까지 기다린다.
            if (AreaAutomatic && !AreaTargeting && AreaRemaining <= 0
                && Vector2.Distance(Player.transform.position, point) <= AreaRange)
                FireSkillArea(point);
        }
        public void CancelTargeting()
        {
            AreaTargeting = false; BoltTargeting = false;
            targetPreview.gameObject.SetActive(false); boltPreview.gameObject.SetActive(false);
        }
        public bool ToggleEquipment(int index)
        {
            if (CombatPaused) return false;
            if (!Inventory.Toggle(index)) { Notify("장비를 배치할 빈 공간이 없어."); return false; }
            Player.Recalculate(Inventory); return true;
        }
        public bool PlaceEquipment(int id, int x, int y)
        {
            if (CombatPaused) return false;
            if (!Inventory.Place(id, x, y)) { Notify("경계 또는 다른 장비와 겹쳐 배치할 수 없어."); return false; }
            Player.Recalculate(Inventory); return true;
        }
        public bool RemoveEquipment(int id)
        {
            if (CombatPaused || !Inventory.Remove(id)) return false;
            Player.Recalculate(Inventory); return true;
        }
        public bool DrawEquipment()
        {
            if (CombatPaused) return false;
            if (Gold < EquipmentCatalog.DrawPrice) { Notify("장비 뽑기에 골드 30이 필요해."); return false; }
            EquipmentDefinition definition = EquipmentCatalog.At(Random.Range(0, EquipmentCatalog.Count));
            if (Inventory.Add(new EquipmentItem(definition)) == 0) return false;
            Gold -= EquipmentCatalog.DrawPrice;
            Notify($"{definition.Name} 획득! 보유 목록에서 배치해줘.");
            return true;
        }
        internal void RecordKill(SlimeEnemy enemy)
        {
            if (CombatPaused || !enemies.Contains(enemy)) return;
            Kills = StageRules.Add(Kills, 1);
            Gold = StageRules.Add(Gold, enemy.GoldReward);
            Experience = StageRules.Add(Experience, enemy.ExperienceReward);
            if (enemy.IsBoss)
            {
                if (Phase == BattlePhase.BossBattle && enemy == Boss) RequestTransition(Transition.NextStage);
                return;
            }
            if (!Farming) return;
            StageKills = Mathf.Min(KillGoal, StageRules.Add(StageKills, 1));
            if (ProgressKills >= KillGoal) RequestTransition(Transition.BossIntro);
        }
        public void OnPlayerRevived()
        {
            Debug.Log($"[HP 0 복귀] stage={Stage}, phase={Phase}, pending={pendingTransition}, boss={Boss != null}, HP={Player.Health}/{Player.MaxHealth}, revivals={Player.Revivals}", this);
            if (Phase == BattlePhase.BossIntro)
            {
                Debug.LogWarning($"[HP 0 복귀] 피해가 차단되어야 하는 등장 연출 중 복귀 요청. stage={Stage}, pending={pendingTransition}", this);
                return;
            }
            if (Phase == BattlePhase.BossBattle && (Boss == null || !Boss.Alive || !enemies.Contains(Boss)))
                Debug.LogWarning($"[HP 0 복귀] 보스 전투 상태와 보스 등록이 일치하지 않음. stage={Stage}, pending={pendingTransition}", this);
            else if (Farming && Boss != null)
                Debug.LogWarning($"[HP 0 복귀] 파밍 상태에 보스가 남아 있음. stage={Stage}, phase={Phase}", this);
            RequestTransition(Transition.RestartStage);
        }
        void RequestTransition(Transition transition)
        {
            if (pendingTransition != Transition.None)
            {
                if (pendingTransition != transition)
                    Debug.LogWarning($"[전투 전환] 충돌한 요청을 무시함. stage={Stage}, phase={Phase}, pending={pendingTransition}, requested={transition}", this);
                return;
            }
            pendingTransition = transition;
        }
        bool ApplyPendingTransition()
        {
            Transition transition = pendingTransition;
            if (transition == Transition.None) return false;
            pendingTransition = Transition.None;
            ClearBattlefield();
            if (transition == Transition.BossIntro)
            {
                Phase = BattlePhase.BossIntro;
                hud.CloseInventory();
                Vector2 point = new Vector2(ArenaBounds.center.x,
                    Player.transform.position.y > ArenaBounds.center.y ? ArenaBounds.yMin + 2 : ArenaBounds.yMax - 2);
                Boss = CreateEnemy(point, Element.Neutral, true);
                normalCameraPosition = BattleCamera.transform.position;
                normalCameraSize = BattleCamera.orthographicSize;
                introElapsed = 0; introDuration = Mathf.Max(.1f, StageBalance.BossIntroDuration);
                Notify($"스테이지 {Stage} · 보스 등장!");
            }
            else
            {
                if (transition == Transition.NextStage)
                {
                    Stage = StageRules.Add(Stage, 1);
                    Notify($"보스 처치! · 스테이지 {Stage} 진입");
                }
                else
                {
                    Notify($"스테이지 {Stage} 재시작 · 보스 도전 게이지 초기화");
                }
                StageKills = RetryKills = 0;
                Phase = BattlePhase.Farming;
                SpawnInitialEnemies();
                if (transition == Transition.RestartStage)
                    Debug.Log($"[HP 0 복귀 완료] stage={Stage}, phase={Phase}, HP={Player.Health}/{Player.MaxHealth}, firstKills={StageKills}, retryKills={RetryKills}, enemies={enemies.Count}", this);
            }
            return true;
        }
        void SpawnInitialEnemies()
        {
            spawnTimer = Mathf.Max(.1f, SpawnInterval);
            for (int i = 0; i < Mathf.Min(6, EnemyLimit); i++) SpawnFromEdge();
        }
        void ClearBattlefield()
        {
            CancelTargeting();
            foreach (SlimeEnemy enemy in enemies)
            {
                if (enemy == null) continue;
                // 전환으로 제거한 적은 처치·보상으로 계산하지 않는다.
                enemy.gameObject.SetActive(false); Destroy(enemy.gameObject);
            }
            enemies.Clear(); Boss = null;
            for (int i = activeBullets.Count - 1; i >= 0; i--)
            {
                if (activeBullets[i] != null) activeBullets[i].Despawn();
                else activeBullets.RemoveAt(i);
            }
        }
        void TickBossIntro(float delta)
        {
            // 전투 시계만 정지한다. 전역 timeScale은 바꾸지 않아 카메라·HUD는 계속 갱신된다.
            nextBolt += delta; nextArea += delta;
            introElapsed += delta;
            float time = Mathf.Clamp01(introElapsed / introDuration);
            float focus = time < .2f ? Mathf.SmoothStep(0, 1, time / .2f)
                : time > .75f ? 1 - Mathf.SmoothStep(0, 1, (time - .75f) / .25f) : 1;
            if (Boss != null)
            {
                Vector3 point = Boss.transform.position + Vector3.up * .5f;
                point.z = normalCameraPosition.z;
                BattleCamera.transform.position = Vector3.Lerp(normalCameraPosition, point, focus);
                BattleCamera.orthographicSize = Mathf.Lerp(normalCameraSize, Mathf.Min(normalCameraSize, 4.5f), focus);
            }
            if (time < 1) return;
            RestoreBattleCamera();
            Phase = BattlePhase.BossBattle;
            Notify($"스테이지 {Stage} · 보스 전투");
        }
        void RestoreBattleCamera()
        {
            if (BattleCamera == null) return;
            BattleCamera.transform.position = normalCameraPosition;
            BattleCamera.orthographicSize = normalCameraSize;
        }
        void OnDisable()
        {
            if (Phase == BattlePhase.BossIntro) RestoreBattleCamera();
        }
        public void Notify(string text) { Message = text; messageUntil = Time.unscaledTime + 3.5f; }
        public void FlashAt(Vector2 point, float radius, Color color, float duration)
        {
            StartCoroutine(Fade(Visuals.Shape("Impact", runtimeRoot, point,
                Vector2.one * radius * 2, color, 25), duration));
        }
        IEnumerator Fade(SpriteRenderer renderer, float duration)
        {
            Color color = renderer.color; float remaining = duration;
            while (remaining > 0 && renderer != null)
            {
                remaining -= Time.deltaTime;
                renderer.color = new Color(color.r, color.g, color.b, color.a * Mathf.Max(0, remaining / duration));
                yield return null;
            }
            if (renderer != null) Destroy(renderer.gameObject);
        }
        void OnDestroy() { StopAllCoroutines(); Visuals?.Dispose(); }
    }
}
