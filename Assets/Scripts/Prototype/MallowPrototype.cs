using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MallowSpellpack
{
    public sealed partial class MallowPrototype : MonoBehaviour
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
        [Header("스테이지·보스 밸런스")]
        public StageRules StageBalance = new StageRules();
        public string PlayerNickname = "말랑이";
        [Header("수동 레벨업·카드 밸런스")]
        public LevelUpRules LevelBalance = new LevelUpRules();
        [Header("땅울림 밸런스")]
        [Min(0)] public float EarthPower = 1.8f, EarthCooldown = 4f, EarthLength = 4f, EarthWidth = 2.8f;
        public bool EarthRulesConfigured = true;

        public PrototypeVisuals Visuals
        {
            get; private set;
        }
        public EquipmentInventory Inventory
        {
            get; private set;
        }
        public PlayerAgent Player
        {
            get; private set;
        }
        public Camera BattleCamera
        {
            get; private set;
        }
        public IReadOnlyList<SlimeEnemy> Enemies => enemies;
        public int Kills
        {
            get; private set;
        }
        public int Gold
        {
            get; private set;
        }
        public int Experience
        {
            get; private set;
        }
        public SkillProgression Skills
        {
            get; private set;
        }
        public PermanentProgression Permanent
        {
            get; private set;
        }
        public bool CardSelectionOpen => Skills != null && Skills.Choosing;
        public bool CanLevelUp => !CombatPaused && !InventoryOpen && Skills != null && Skills.CanBegin(Experience, LevelBalance);
        public int Stage { get; private set; } = 1;
        public int StageKills
        {
            get; private set;
        }
        public int RetryKills
        {
            get; private set;
        }
        public BattlePhase Phase { get; private set; } = BattlePhase.Farming;
        public SlimeEnemy Boss
        {
            get; private set;
        }
        public bool Farming => Phase == BattlePhase.Farming || Phase == BattlePhase.RetryFarming;
        public bool SaveBlocked => saveStore != null && saveStore.WritesBlocked;
        public bool CombatPaused => SaveBlocked || CardSelectionOpen || Time.frameCount == cardResumeFrame
            || Phase == BattlePhase.BossIntro || pendingTransition != Transition.None;
        public int ProgressKills => StageKills;
        public int KillGoal => StageBalance.Goal(Stage);
        public bool AreaTargeting
        {
            get; private set;
        }
        public bool BoltTargeting
        {
            get; private set;
        }
        public bool BoltAutomatic
        {
            get; private set;
        }
        public bool AreaAutomatic
        {
            get; private set;
        }
        public bool EarthAutomatic
        {
            get; private set;
        }
        public bool EarthAvailable => EarthRulesConfigured && EarthPower > 0 && EarthCooldown > 0 && EarthLength > 0 && EarthWidth > 0;
        public float BoltRemaining => CardSelectionOpen ? pausedBolt : Mathf.Max(0, nextBolt - Time.time);
        public float AreaRemaining => CardSelectionOpen ? pausedArea : Mathf.Max(0, nextArea - Time.time);
        public float EarthRemaining => CardSelectionOpen ? pausedEarth : Mathf.Max(0, nextEarth - Time.time);
        public float BaseSkillPower(SkillId id) => id == SkillId.WaterBolt ? BoltPower : id == SkillId.FireArea ? AreaPower
            : id == SkillId.Earthquake ? EarthPower : id == SkillId.WindWall ? windRules.Power
            : id == SkillId.ChainLightning ? lightningRules.Power : id == SkillId.FlameWall ? flameRules.Power : electricRules.Power;
        public Element SkillElement(SkillId id) => Skills.Definitions[id].Element;
        public float SkillPower(SkillId id) => BaseSkillPower(id)
            * LevelBalance.Multiplier(Skills != null ? Skills.Rank(id) : 1) * (Skills != null ? Skills.DamageMultiplier(id) : 1)
            * (id == SkillId.Earthquake ? 1 : Inventory.MagicSkillMultiplier);
        public float SkillCooldown(float seconds) => seconds * Inventory.CooldownMultiplier;
        public float SkillSize(SkillId id) => (id == SkillId.WaterBolt ? waterSize : 1)
            * (id == SkillId.ChainLightning && lightningRules != null ? lightningRules.Size : 1)
            * (Skills != null ? Skills.SizeMultiplier(id) : 1);
        public string Message
        {
            get; private set;
        }
        public bool InventoryOpen => hud != null && hud.AnyMenuOpen;
        public Rect ArenaBounds => Rect.MinMaxRect(-5.1f, -6.5f, 5.1f, 7f);
        public int CreatedBulletCount
        {
            get; private set;
        }
        public int ActiveBulletCount => activeBullets.Count;

        enum Transition
        {
            None, BossIntro, RestartStage, NextStage
        }
        Transition pendingTransition;
        readonly List<SlimeEnemy> enemies = new List<SlimeEnemy>(MaxEnemies);
        readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        readonly Queue<SpellBolt> bulletPool = new Queue<SpellBolt>();
        readonly List<SpellBolt> activeBullets = new List<SpellBolt>();
        PrototypeHud hud;
        private LevelUpHud cardHud;
        public void RefreshMenuVisibility() => cardHud?.RefreshMenuVisibility();
        SpriteRenderer targetPreview, boltPreview;
        Transform runtimeRoot;
        private Transform activeEnemiesRoot, activeProjectilesRoot, enemyPoolRoot, projectilePoolRoot;
        private const int RetainedProjectileLimit = 64;
        float spawnTimer, nextBolt, nextArea, messageUntil;
        int spawnSide, targetingStartedFrame;
        Vector2 previewPoint, boltAimPoint;
        int screenWidth, screenHeight;
        float introElapsed, introDuration, normalCameraSize;
        Vector3 normalCameraPosition;
        float pausedBolt, pausedArea, pausedEarth, nextEarth;
        int cardResumeFrame = -1;
        Rect lastSafeArea;
        bool cardFocusLost;
        bool applicationFocused = true, applicationPaused;
        float cardFocusLostAt;
        private readonly Dictionary<int, PetCompanion> companions = new Dictionary<int, PetCompanion>();
        private readonly List<EquipmentItem> placedPets = new List<EquipmentItem>();
        private readonly List<int> removedPets = new List<int>();
        private int companionInventoryVersion = -1;
        private bool foodPreview;
        private Transform companionsRoot;
        private int lastExpansionReward;
        public bool PetFoodPreview
        {
            get => foodPreview;
            set { foodPreview = value; foreach (PetCompanion companion in companions.Values) companion.FoodRequested = value; }
        }
        private GameTablesDto gameData;
        private PlayerSaveStore saveStore;
        private PlayerSaveDto loadedProgress;
        private bool initialized;
        private bool saveDirty;
        private float nextSave;
        private float waterSize = 1;
        private float waterDistance = 17.6f;

        void Awake()
        {
            gameData = GameData.Current;
            StageBalance = JsonUtility.FromJson<StageRules>(JsonUtility.ToJson(gameData.Stage));
            LevelBalance = JsonUtility.FromJson<LevelUpRules>(JsonUtility.ToJson(gameData.LevelUp));
            EnemyHealth = gameData.Enemy.Health;
            EnemySpeed = gameData.Enemy.Speed;
            SpawnInterval = gameData.Enemy.SpawnInterval;
            foreach (SkillDataDto skill in gameData.Skills)
            {
                switch (skill.Id)
                {
                    case SkillId.WaterBolt:
                        BoltPower = skill.Power;
                        BoltCooldown = skill.Cooldown;
                        waterSize = skill.Size;
                        waterDistance = skill.Range;
                        break;
                    case SkillId.FireArea:
                        AreaPower = skill.Power;
                        AreaCooldown = skill.Cooldown;
                        AreaRadius = skill.Size;
                        AreaRange = skill.Range;
                        break;
                    case SkillId.Earthquake:
                        EarthPower = skill.Power;
                        EarthCooldown = skill.Cooldown;
                        EarthLength = skill.Size;
                        EarthWidth = skill.Range;
                        break;
                    case SkillId.WindWall:
                        windRules = skill;
                        break;
                    case SkillId.ChainLightning:
                        lightningRules = skill;
                        break;
                    case SkillId.FlameWall: flameRules = skill; break;
                    case SkillId.ElectricOrb: electricRules = skill; break;
                }
            }

            if (StageBalance == null)
                StageBalance = new StageRules();
            if (LevelBalance == null)
                LevelBalance = new LevelUpRules();
            if (EarthPower <= 0)
                EarthPower = 1.8f;
            if (EarthCooldown <= 0)
                EarthCooldown = 4f;
            if (EarthLength <= 0)
                EarthLength = 4f;
            if (EarthWidth <= 0)
                EarthWidth = 2.8f;
            EarthRulesConfigured = true;
            Skills = new SkillProgression(LevelBalance, EarthAvailable);
            Permanent = new PermanentProgression(gameData.Upgrades);
            Visuals = new PrototypeVisuals();
            runtimeRoot = new GameObject("PrototypeRuntime").transform;
            runtimeRoot.SetParent(transform, false);
            companionsRoot = RuntimeGroup("Companions", runtimeRoot);
            activeEnemiesRoot = RuntimeGroup("ActiveEnemies", runtimeRoot);
            activeProjectilesRoot = RuntimeGroup("ActiveProjectiles", runtimeRoot);
            Transform poolRoot = RuntimeGroup("InactivePool", runtimeRoot);
            enemyPoolRoot = RuntimeGroup("Enemies", poolRoot);
            projectilePoolRoot = RuntimeGroup("Projectiles", poolRoot);
            poolRoot.gameObject.SetActive(false);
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
            PrepareEnemies();
            Inventory = new EquipmentInventory();
            foreach (string id in new[] { "staff", "slime", "shoes", "water", "fire" })
            {
                Inventory.Add(new EquipmentItem(EquipmentCatalog.Find(id)));
            }
            string saveDirectory = System.IO.Path.Combine(Application.persistentDataPath, "Saves");
#if UNITY_EDITOR
            string isolatedDirectory = UnityEditor.SessionState.GetString("Mallow.SaveChecks.Directory", "");
            if (!string.IsNullOrEmpty(isolatedDirectory))
            {
                string library = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Library"))
                    + System.IO.Path.DirectorySeparatorChar;
                string resolved = System.IO.Path.GetFullPath(isolatedDirectory);
                if (!resolved.StartsWith(library, System.StringComparison.OrdinalIgnoreCase))
                {
                    throw new System.InvalidOperationException("저장 검사의 경로는 프로젝트 Library 안이어야 합니다.");
                }
                saveDirectory = resolved;
            }
            else if (UnityEditor.SessionState.GetBool("MallowPrototypeChecks.Pending", false))
            {
                saveDirectory = System.IO.Path.Combine(Application.temporaryCachePath,
                    "PrototypeChecks-" + System.Guid.NewGuid().ToString("N"));
            }
#endif
            saveStore = new PlayerSaveStore(saveDirectory);
            bool loaded = saveStore.TryLoad(ApplySavedProgress, out bool recovered);
            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(runtimeRoot, false);
            Player = playerObject.AddComponent<PlayerAgent>();
            Player.BaseAttack = gameData.Player.Attack;
            Player.BaseHealth = gameData.Player.MaxHealth;
            Player.BaseDefense = gameData.Player.Defense;
            Player.Initialize(this);
            if (loadedProgress != null)
            {
                Player.LoadHealth(loadedProgress.Health);
            }
            targetPreview = Visuals.SkillShape("AreaPreview", runtimeRoot, Vector3.zero,
                Vector2.one * (AreaRadius * 2), new Color(1, .45f, .2f, .24f), 5);
            targetPreview.gameObject.SetActive(false);
            boltPreview = Visuals.SkillShape("BoltAimLine", runtimeRoot, Vector3.zero,
                new Vector2(1, .065f), new Color(1f, .08f, .08f), 26, false);
            boltPreview.gameObject.SetActive(false);
            hud = gameObject.AddComponent<PrototypeHud>();
            hud.Initialize(this);
            cardHud = gameObject.AddComponent<LevelUpHud>();
            cardHud.Initialize(this);
            if (loadedProgress != null && gameData.RestoreBossBattle
                && (loadedProgress.Phase == BattlePhase.BossIntro || loadedProgress.Phase == BattlePhase.BossBattle))
            {
                Phase = BattlePhase.Farming;
                RequestTransition(Transition.BossIntro);
                ApplyPendingTransition();
                Boss.LoadHealth(loadedProgress.BossHealth);
            }
            else
            {
                if (StageKills >= KillGoal && !CardSelectionOpen)
                {
                    RequestTransition(Transition.BossIntro);
                    ApplyPendingTransition();
                }
                else
                {
                    SpawnInitialEnemies();
                }
            }

            initialized = true;
            Skills.Changed += OnProgressChanged;
            Permanent.Changed += OnProgressChanged;
            applicationFocused = Application.isFocused;
            if (CardSelectionOpen)
            {
                SyncCardFocus();
            }

            Notify(saveStore.WritesBlocked ? (loaded ? "백업 복원 완료 · 원본 보호를 위해 저장 차단 (Console 확인)"
                    : "저장 복원 실패 · 원본 유지 · 저장 차단 (Console 확인)")
                : loaded ? (recovered ? "백업에서 성장 상태를 복구했습니다" : "성장 상태를 불러왔습니다")
                : "스킬 좌클릭: 수동 조준 · 우클릭: 자동 사용 켜기/끄기");
            if (saveStore.LastError != null)
            {
                Debug.LogWarning("[저장 복원] " + saveStore.LastError, this);
            }

            MarkProgressChanged(true);
        }

        void FitViewport()
        {
            screenWidth = Screen.width;
            screenHeight = Screen.height;
            lastSafeArea = Screen.safeArea;
            BattleCamera.rect = PrototypeUi.BattleCameraRect;
        }

        private static Transform RuntimeGroup(string name, Transform parent)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        void BuildFloor()
        {
            GameObject prefab = Resources.Load<GameObject>("ArenaEnvironment");
            if (prefab == null) throw new System.InvalidOperationException("ArenaEnvironment prefab missing");
            Instantiate(prefab, runtimeRoot, false).GetComponent<ArenaEnvironment>().Build(ArenaBounds);
        }
        void Update()
        {
            if (saveDirty && Time.unscaledTime >= nextSave)
            {
                SaveProgress();
            }
            if (screenWidth != Screen.width || screenHeight != Screen.height || lastSafeArea != Screen.safeArea)
                FitViewport();
            if (Time.unscaledTime > messageUntil)
                Message = saveStore != null && saveStore.WritesBlocked
                    ? "저장 차단 · 기존 진행 보호 중 (Console 확인)" : "";
            if (SaveBlocked)
                return;
            if (CardSelectionOpen)
            {
                if (!cardFocusLost)
                    ResolveCard(true);
                return;
            }
            if (Time.frameCount == cardResumeFrame)
                return;
            float delta = Time.deltaTime;
            bool transitioned = ApplyPendingTransition();
            if (Phase == BattlePhase.BossIntro)
            {
                TickBossIntro(delta);
                return;
            }
            if (transitioned)
                return;
            ReleaseInactiveEnemies();
            Player.Tick(this, delta);
            TickPet(delta);
            foreach (SlimeEnemy enemy in enemies)
            {
                if (CombatPaused)
                    break;
                enemy.Tick(Player.transform.position, delta);
            }
            if (ApplyPendingTransition())
                return;
            spawnTimer -= delta;
            if (Farming && spawnTimer <= 0 && enemies.Count < EnemyLimit)
            {
                spawnTimer = Mathf.Max(.1f, SpawnInterval);
                SpawnFromEdge();
            }
            HandleInput();
            TickAutomaticSkills();
            if (ApplyPendingTransition())
                return;
            if (BoltTargeting)
                RefreshBoltPreview();
        }

        void HandleInput()
        {
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame
                && hud.TryToggleAutomaticSkill(Mouse.current.position.ReadValue()))
                return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                    CancelTargeting();
                if (!InventoryOpen && keyboard.digit1Key.wasPressedThisFrame)
                    UseSkill(Skills.SlotSkill(0));
                if (!InventoryOpen && keyboard.digit2Key.wasPressedThisFrame)
                    UseSkill(Skills.SlotSkill(1));
                if (!InventoryOpen && keyboard.digit3Key.wasPressedThisFrame)
                    UseSkill(Skills.SlotSkill(2));
                if (!InventoryOpen && keyboard.digit4Key.wasPressedThisFrame)
                    UseSkill(Skills.SlotSkill(3));
                if (!InventoryOpen && keyboard.digit5Key.wasPressedThisFrame)
                    UseSkill(Skills.SlotSkill(4));
            }
            if ((!AreaTargeting && !BoltTargeting) || InventoryOpen)
                return;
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
                if (Mouse.current.rightButton.wasPressedThisFrame)
                {
                    CancelTargeting();
                    return;
                }
            }
            else
                return;
            // 스킬 선택 입력이 같은 프레임에 발사 입력으로 사용되지 않게 한다.
            if (Time.frameCount == targetingStartedFrame)
                return;
            AimAtScreenPoint(screenPoint, pressed);
        }

        public bool AimAtScreenPoint(Vector2 screenPoint, bool confirm)
        {
            if (CombatPaused || (!BoltTargeting && !AreaTargeting) || InventoryOpen
                || !BattleCamera.pixelRect.Contains(screenPoint) || PointerOverUi(screenPoint))
                return false;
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
            if (EventSystem.current == null)
                return false;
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
            if (CombatPaused)
                return null;
            SlimeEnemy nearest = null;
            float distance = float.MaxValue;
            foreach (SlimeEnemy enemy in enemies)
            {
                if (enemy == null || !enemy.Alive)
                    continue;
                float square = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
                if (square < distance)
                {
                    nearest = enemy;
                    distance = square;
                }
            }
            return nearest;
        }
        public SlimeEnemy SpawnFromEdge()
        {
            if (!Farming || CombatPaused)
                return null;
            // 네 변을 번갈아 사용해서 초반에도 사방 출현을 확인할 수 있다.
            Vector2 point;
            switch (spawnSide++ % 4)
            {
                case 0:
                    point = new Vector2(ArenaBounds.xMin, Random.Range(ArenaBounds.yMin, ArenaBounds.yMax));
                    break;
                case 1:
                    point = new Vector2(ArenaBounds.xMax, Random.Range(ArenaBounds.yMin, ArenaBounds.yMax));
                    break;
                case 2:
                    point = new Vector2(Random.Range(ArenaBounds.xMin, ArenaBounds.xMax), ArenaBounds.yMax);
                    break;
                default:
                    point = new Vector2(Random.Range(ArenaBounds.xMin, ArenaBounds.xMax), ArenaBounds.yMin);
                    break;
            }
            return SpawnGroupAt(point);
        }
        public SlimeEnemy SpawnEnemy(Vector2 point, Element element)
            => SpawnEnemy(point, element, "slime");

        SlimeEnemy CreateEnemy(Vector2 point, Element element, bool boss)
            => CreatePooledEnemy(point, element, boss, "slime");

        public SpellBolt FireBolt(Vector2 direction, Element element, float power, int pierces, float speed,
            float sizeMultiplier = 1, float maximumDistance = 0, float dischargeRadius = 0)
        {
            if (CombatPaused)
                return null;
            if (BulletPrefab == null)
            {
                Debug.LogError("Bullet 프리팹 연결이 필요합니다.", this);
                return null;
            }
            SpellBolt bullet = null;
            while (bulletPool.Count > 0 && bullet == null)
                bullet = bulletPool.Dequeue();
            if (bullet == null)
            {
                bullet = Instantiate(BulletPrefab, projectilePoolRoot);
                bullet.name = "Projectile";
                CreatedBulletCount++;
            }
            bullet.transform.SetParent(activeProjectilesRoot, true);
            bullet.transform.position = Player.transform.position + (Vector3)(direction.normalized * .5f);
            bullet.Initialize(this, direction, element, power, pierces, speed, sizeMultiplier, maximumDistance, dischargeRadius);
            bullet.gameObject.SetActive(true);
            activeBullets.Add(bullet);
            return bullet;
        }
        public void RecycleBullet(SpellBolt bullet)
        {
            if (!activeBullets.Remove(bullet))
                return;
            bullet.gameObject.SetActive(false);
            if (bulletPool.Count >= RetainedProjectileLimit)
            {
                Destroy(bullet.gameObject);
                return;
            }
            bullet.transform.SetParent(projectilePoolRoot, false);
            bulletPool.Enqueue(bullet);
        }
        public bool BeginBoltTargeting()
            => BeginProjectileTargeting(SkillId.WaterBolt);
        private bool BeginProjectileTargeting(SkillId id)
        {
            if (CombatPaused || InventoryOpen || !Skills.IsActive(id) || SkillRemaining(id) > 0)
                return false;
            if (BoltTargeting && projectileSkill == id)
            {
                CancelTargeting();
                return true;
            }
            CancelTargeting();
            projectileSkill = id;
            BoltTargeting = true;
            targetingStartedFrame = Time.frameCount;
            boltAimPoint = (Vector2)Player.transform.position + Player.Facing * 3;
            RefreshBoltPreview();
            boltPreview.gameObject.SetActive(true);
            Notify(Skills.Definitions[id].Name + " · 방향 조준 후 클릭 / 드래그 후 떼어 발사");
            return true;
        }
        public bool CastBolt(Vector2 point)
        {
            if (CombatPaused || !BoltTargeting || InventoryOpen || SkillRemaining(projectileSkill) > 0)
                return false;
            if (!(projectileSkill == SkillId.ElectricOrb ? FireElectricOrb(point) : FireSkillBolt(point)))
                return false;
            CancelTargeting();
            Notify(Skills.Definitions[projectileSkill].Name + " · 지정한 방향으로 발사");
            return true;
        }
        bool FireSkillBolt(Vector2 point)
        {
            Vector2 direction = point - (Vector2)Player.transform.position;
            if (direction.sqrMagnitude < .04f)
                return false;
            if (FireBolt(direction.normalized, SkillElement(SkillId.WaterBolt), SkillPower(SkillId.WaterBolt), 2, 11f,
                SkillSize(SkillId.WaterBolt), waterDistance) == null)
                return false;
            nextBolt = Time.time + SkillCooldown(BoltCooldown);
            return true;
        }
        public bool BeginAreaTargeting()
        {
            if (CombatPaused || InventoryOpen || !Skills.IsActive(SkillId.FireArea) || AreaRemaining > 0)
                return false;
            if (AreaTargeting)
            {
                CancelTargeting();
                return true;
            }
            CancelTargeting();
            targetingStartedFrame = Time.frameCount;
            AreaTargeting = true;
            targetPreview.transform.localScale = Vector2.one * (AreaRadius * SkillSize(SkillId.FireArea) * 2);
            previewPoint = ClampAreaPoint((Vector2)Player.transform.position + Player.Facing * 2.5f);
            targetPreview.transform.position = previewPoint;
            targetPreview.gameObject.SetActive(true);
            Notify("불꽃 장판 · 전투 화면에서 시전 위치 선택 / 다시 누르면 취소");
            return true;
        }
        public bool CastArea(Vector2 point)
        {
            if (CombatPaused || !AreaTargeting || InventoryOpen || AreaRemaining > 0)
                return false;
            FireSkillArea(point);
            CancelTargeting();
            Notify("불꽃 장판 · 지정 범위 피해");
            return true;
        }
        void FireSkillArea(Vector2 point)
        {
            Vector2 center = ClampAreaPoint(point);
            nextArea = Time.time + SkillCooldown(AreaCooldown);
            float radius = AreaRadius * SkillSize(SkillId.FireArea);
            float power = SkillPower(SkillId.FireArea) * Player.DamageMultiplier;
            foreach (SlimeEnemy enemy in enemies)
                if (enemy != null && enemy.Alive && Vector2.Distance(enemy.transform.position, center) <= radius + enemy.Radius)
                    enemy.TakeDamage(CombatRules.Damage(Player.Snapshot(DamageType.Magical), power, SkillElement(SkillId.FireArea),
                        Player.Bonus, enemy.Resistance), this);
            StartCoroutine(FireAreaEffect(center, radius));
        }
        public void ToggleAutomaticSkill(bool bolt)
        {
            if (CombatPaused || InventoryOpen)
                return;
            if (bolt)
            {
                BoltAutomatic = !BoltAutomatic;
                if (BoltTargeting)
                    CancelTargeting();
            }
            else
            {
                AreaAutomatic = !AreaAutomatic;
                if (AreaTargeting)
                    CancelTargeting();
            }
            bool automatic = bolt ? BoltAutomatic : AreaAutomatic;
            Notify((bolt ? "물방울" : "불꽃 장판") + (automatic ? " · 자동 사용 켜짐" : " · 자동 사용 꺼짐"));
        }
        void TickAutomaticSkills()
        {
            if (CombatPaused || Time.deltaTime <= 0)
                return;
            TickFusionSkills();
            SlimeEnemy target = NearestEnemy(Player.transform.position);
            if (target == null)
                return;
            Vector2 point = target.transform.position;
            if (BoltAutomatic && Skills.IsActive(SkillId.WaterBolt) && !BoltTargeting && BoltRemaining <= 0)
                FireSkillBolt(point);
            // 지역 지정 사거리 안에 적이 들어올 때까지 기다린다.
            if (AreaAutomatic && Skills.IsActive(SkillId.FireArea) && !AreaTargeting && AreaRemaining <= 0
                && Vector2.Distance(Player.transform.position, point) <= AreaRange)
                FireSkillArea(point);
            if (EarthAutomatic && EarthAvailable && Skills.IsActive(SkillId.Earthquake) && EarthRemaining <= 0)
            {
                Vector2 offset = point - (Vector2)Player.transform.position;
                float size = SkillSize(SkillId.Earthquake);
                if (InsideEarthquake(offset, Player.Facing, target.Radius, EarthLength * size, EarthWidth * size))
                    CastEarthquake(true);
            }
            if (WindAutomatic && Skills.IsActive(SkillId.WindWall) && WindRemaining <= 0
                && WindHasTarget())
                CastWindWall(true);
            if (LightningAutomatic && Skills.IsActive(SkillId.ChainLightning) && LightningRemaining <= 0)
                CastChainLightning(true);
        }
        bool InsideEarthquake(Vector2 offset, Vector2 forward, float radius, float length, float width)
        {
            float along = Vector2.Dot(offset, forward) - length * .5f;
            float across = Vector2.Dot(offset, new Vector2(-forward.y, forward.x));
            float a = length * .5f + radius, b = width * .5f + radius;
            return along * along / (a * a) + across * across / (b * b) <= 1;
        }
        public bool CastEarthquake(bool automatic = false)
        {
            if (CombatPaused || (!automatic && InventoryOpen) || !EarthAvailable || !Skills.IsActive(SkillId.Earthquake) || EarthRemaining > 0)
                return false;
            CancelTargeting();
            nextEarth = Time.time + SkillCooldown(EarthCooldown);
            Vector2 origin = Player.transform.position, forward = Player.Facing.normalized;
            AttackSnapshot attack = Player.Snapshot(DamageType.Physical);
            float power = SkillPower(SkillId.Earthquake) * Player.DamageMultiplier;
            float size = SkillSize(SkillId.Earthquake), length = EarthLength * size, width = EarthWidth * size;
            ElementValues bonus = Player.Bonus;
            foreach (SlimeEnemy enemy in enemies)
                if (enemy != null && enemy.Alive && InsideEarthquake((Vector2)enemy.transform.position - origin, forward, enemy.Radius, length, width))
                    enemy.TakeDamage(CombatRules.Damage(attack, power, SkillElement(SkillId.Earthquake), bonus, enemy.Resistance), this);
            StartCoroutine(EarthWave(origin, forward, length, width));
            Notify("땅울림 · 전방 타원형 범위");
            return true;
        }
        public void ToggleEarthAutomatic()
        {
            if (CombatPaused || InventoryOpen || !EarthAvailable || Skills.Rank(SkillId.Earthquake) <= 0)
                return;
            EarthAutomatic = !EarthAutomatic;
            Notify("땅울림 · 자동 사용 " + (EarthAutomatic ? "켜짐" : "꺼짐"));
        }
        IEnumerator EarthWave(Vector2 origin, Vector2 forward, float length, float width)
        {
            var root = new GameObject("EarthWave").transform;
            root.SetParent(runtimeRoot, false);
            root.position = origin + forward * (length * .5f);
            root.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg - 90);
            var tiles = new List<SpriteRenderer>();
            var positions = new List<Vector3>();
            for (int y = 0; y < 7; y++)
                for (int x = -3; x <= 3; x++)
                {
                    Vector2 p = new Vector2(x / 3.5f, (y - 3) / 3.5f);
                    if (p.sqrMagnitude > 1)
                        continue;
                    Vector3 position = new Vector3(p.x * width * .5f, p.y * length * .5f, 0);
                    positions.Add(position);
                    tiles.Add(Visuals.SkillShape("GroundWave", root, position, new Vector2(width / 8, length / 8),
                        PrototypeVisuals.ElementColor(SkillElement(SkillId.Earthquake)), -4, false));
                }
            float elapsed = 0;
            const float duration = .65f;
            while (elapsed < duration && root != null)
            {
                if (!CombatPaused)
                    elapsed += Time.deltaTime;
                for (int i = 0; i < tiles.Count; i++)
                {
                    float wave = Mathf.Sin(elapsed * 18 - positions[i].y * 4) * .14f;
                    tiles[i].transform.localPosition = positions[i] + Vector3.up * wave;
                    Color color = PrototypeVisuals.ElementColor(SkillElement(SkillId.Earthquake));
                    color.a = 1 - Mathf.Clamp01(elapsed / duration);
                    tiles[i].color = color;
                }
                yield return null;
            }
            if (root != null)
                Destroy(root.gameObject);
        }
        public void CancelTargeting()
        {
            AreaTargeting = false;
            BoltTargeting = false;
            targetPreview.gameObject.SetActive(false);
            boltPreview.gameObject.SetActive(false);
        }
        public bool BeginLevelUp()
        {
            if (!CanLevelUp)
                return false;
            float bolt = BoltRemaining, area = AreaRemaining;
            if (!Skills.Begin(Experience, LevelBalance, Time.unscaledTime, out int cost))
                return false;
            Experience -= cost;
            BeginCardPause(bolt, area);
            Skills.Publish();
            MarkProgressChanged(true);
            return true;
        }
        void BeginCardPause(float bolt, float area)
        {
            pausedBolt = bolt;
            pausedArea = area;
            pausedEarth = Mathf.Max(0, nextEarth - Time.time);
            pausedWind = Mathf.Max(0, nextWind - Time.time);
            pausedLightning = Mathf.Max(0, nextLightning - Time.time);
            pausedFlame = Mathf.Max(0, nextFlame - Time.time);
            pausedElectric = Mathf.Max(0, nextElectric - Time.time);
            SyncCardFocus();
            CancelTargeting();
            // 배낭과 보스 등장 중에는 시작하지 않는다. 카드 화면은 닫을 수 없다.
            Notify("스킬 카드 선택 · 전투 정지");
        }
        public bool PreviewCard(int slot) => !SaveBlocked && Skills.Select(slot, LevelBalance, Time.unscaledTime);
        public bool RerollCards() => !SaveBlocked && Skills.Reroll(LevelBalance, Time.unscaledTime);
        public bool DeleteCard() => !SaveBlocked && Skills.Delete(LevelBalance, Time.unscaledTime);
        public bool ExcludeCard() => !SaveBlocked && Skills.Exclude(LevelBalance, Time.unscaledTime);
        public bool ResolveCard(bool automatic = false)
        {
            if (SaveBlocked || !Skills.Resolve(automatic, LevelBalance, Time.unscaledTime, out SkillCard card))
                return false;
            if (card.IsGold)
                Gold = StageRules.Add(Gold, LevelBalance.FallbackGold);
            if (card.IsFusion)
                ClearConsumedSkillEffects(card.Skill);
            if (!CardSelectionOpen)
            {
                nextBolt = Time.time + pausedBolt;
                nextArea = Time.time + pausedArea;
                nextEarth = Time.time + pausedEarth;
                nextWind = Time.time + pausedWind;
                nextLightning = Time.time + pausedLightning;
                nextFlame = Time.time + pausedFlame;
                nextElectric = Time.time + pausedElectric;
                cardResumeFrame = Time.frameCount;
            }
            Skills.Publish();
            Notify(card.IsGold ? $"카드 보상 · {LevelBalance.FallbackGold}골드"
                : $"{Skills.Definitions[card.Skill].Name} Lv.{Skills.Rank(card.Skill)}");
            if (!CardSelectionOpen && Farming && StageKills >= KillGoal)
            {
                RequestTransition(Transition.BossIntro);
            }

            MarkProgressChanged(true);
            return true;
        }
        public bool BeginSkillRedistribution()
        {
            if (CombatPaused || InventoryOpen)
                return false;
            float bolt = BoltRemaining, area = AreaRemaining;
            if (!Skills.BeginRedistribution(LevelBalance, Time.unscaledTime, out long refund))
                return false;
            ClearElementalEffects();
            Gold = (int)System.Math.Min(int.MaxValue, (long)Gold + refund);
            if (Skills.Choosing)
                BeginCardPause(bolt, area);
            else
                CancelTargeting();
            Skills.Publish();
            Notify($"스킬 투자 초기화 · {refund:N0}골드 반환");
            MarkProgressChanged(true);
            return true;
        }
        public bool EnhanceSkill(SkillId id, bool size)
        {
            if (CombatPaused || !Skills.Enhance(id, size, Gold, out int cost))
                return false;
            Gold -= cost;
            Skills.Publish();
            Notify($"{Skills.Definitions[id].Name} {(size ? "크기" : "피해")} 강화 · {cost}골드");
            MarkProgressChanged(true);
            return true;
        }

        private bool buyingPermanent;
        public bool BuyPermanentUpgrade(UpgradeStat stat)
        {
            if (buyingPermanent || CombatPaused || !Permanent.CanBuy(stat, Gold))
                return false;
            CharacterStatsDto before = Player.Stats;
            int oldHealth = Player.Health;
            CharacterStatsDto after = Player.CalculateStats(Inventory, stat);
            if (!AttributeStats.Different(before, after))
                return false;
            buyingPermanent = true;
            try
            {
                if (!Permanent.TryBuy(stat, Gold, out int cost)) return false;
                Gold -= cost;
                Player.Recalculate(Inventory);
                Player.PreserveHealthRatio(oldHealth, before.MaxHealth);
                Permanent.Publish();
                Notify($"{Permanent.Definition(stat).Name} Lv.{Permanent.Level(stat)} · {cost:N0}골드 사용");
                MarkProgressChanged(true);
                return true;
            }
            finally
            {
                buyingPermanent = false;
            }
        }
        public bool ResetSkillEnhancements()
        {
            long refund = Skills.SpentEnhancementGold;
            if (CombatPaused || refund <= 0 || refund > int.MaxValue - (long)Gold) return false;
            Gold += (int)Skills.ResetEnhancements();
            Skills.Publish();
            MarkProgressChanged(true);
            return true;
        }

        public bool ResetCharacterUpgrades()
        {
            long refund = Permanent.Refund;
            if (buyingPermanent || CombatPaused || refund <= 0 || refund > int.MaxValue - (long)Gold) return false;
            int health = Player.Health, maximum = Player.MaxHealth;
            Permanent.Reset();
            Gold += (int)refund;
            Player.Recalculate(Inventory);
            Inventory.CopyPlacedItems(placedPets);
            placedPets.Sort((a, b) => a.Id.CompareTo(b.Id));
            int kept = 0;
            foreach (EquipmentItem item in placedPets)
                if (item.Definition.Kind == EquipmentKind.Pet && ++kept > Player.Stats.PetCapacity) Inventory.Remove(item.Id);
            Player.Recalculate(Inventory);
            Player.PreserveHealthRatio(health, maximum);
            TickPet(0);
            Permanent.Publish();
            MarkProgressChanged(true);
            return true;
        }

        public int ItemSellPrice(int id)
        {
            EquipmentItem item = Inventory.Find(id);
            if (item == null) return 0;
            foreach (EquipmentDataDto definition in gameData.Equipment)
                if (definition.Id == item.Definition.Id) return definition.SellPrice;
            return 0;
        }

        public bool SellEquipment(int id)
        {
            int price = ItemSellPrice(id);
            if (CombatPaused || price <= 0 || price > int.MaxValue - Gold || !Inventory.Sell(id)) return false;
            Gold += price;
            Player.Recalculate(Inventory);
            TickPet(0);
            MarkProgressChanged(true);
            return true;
        }

        public void OpenRedistributionMenu() => hud.OpenReset();
        void TickPet(float delta)
        {
            if (companionInventoryVersion != Inventory.Version)
            {
                companionInventoryVersion = Inventory.Version;
                Inventory.CopyPlacedItems(placedPets);
                removedPets.Clear();
                foreach (int id in companions.Keys)
                    if (!Inventory.IsPlaced(id)) removedPets.Add(id);
                foreach (int id in removedPets)
                {
                    companions[id].gameObject.SetActive(false);
                    Destroy(companions[id].gameObject);
                    companions.Remove(id);
                }
                int formation = 0;
                foreach (EquipmentItem item in placedPets)
                {
                    if (item.Definition.Kind != EquipmentKind.Pet) continue;
                    if (!companions.TryGetValue(item.Id, out PetCompanion companion))
                    {
                        var go = new GameObject("Pet_" + item.Id);
                        go.transform.SetParent(companionsRoot, false);
                        companion = go.AddComponent<PetCompanion>();
                        companion.Initialize(this, enemyAttacks[enemyDefinitions["slime"].AttackId], item.Definition);
                        companion.Bind(item.Id);
                        companions.Add(item.Id, companion);
                    }
                    companion.FormationIndex = formation++;
                    companion.FoodRequested = foodPreview;
                }
            }
            foreach (PetCompanion companion in companions.Values) companion.Tick(delta);
        }

        public bool UnlockBackpackCell(Vector2Int position)
        {
            if (CombatPaused || !Inventory.Unlock(position))
                return false;
            Player.Recalculate(Inventory);
            Notify($"배낭 1칸 확장 · {Inventory.UnlockedCount}/81칸 · 재화 {Inventory.ExpansionCredits}");
            MarkProgressChanged(true);
            return true;
        }

        public bool FeedPet(int foodId, int petId)
        {
            EquipmentItem food = Inventory.Find(foodId);
            int increase = food == null ? 0 : (int)food.Definition.EffectValue;
            if (CombatPaused || !Inventory.FeedPet(foodId, petId))
                return false;
            Player.Recalculate(Inventory);
            if (companions.TryGetValue(petId, out PetCompanion fedPet)) fedPet.Fed(petId);
            Notify($"펫 간식 사용 · 슬라임 #{petId} 공격력 +{increase}");
            MarkProgressChanged(true);
            return true;
        }
        void OnApplicationFocus(bool focused)
        {
            applicationFocused = focused;
            SyncCardFocus();
            if (!focused)
            {
                SaveProgress();
            }
        }
        void OnApplicationPause(bool paused)
        {
            applicationPaused = paused;
            SyncCardFocus();
            if (paused)
            {
                SaveProgress();
            }
        }
        void SyncCardFocus()
        {
            bool suspended = !applicationFocused || applicationPaused;
            if (suspended && CardSelectionOpen && !cardFocusLost)
            {
                cardFocusLost = true;
                cardFocusLostAt = Time.unscaledTime;
            }
            else if (!suspended && cardFocusLost)
            {
                Skills?.DelayChoice(Mathf.Max(0, Time.unscaledTime - cardFocusLostAt));
                cardFocusLost = false;
            }
        }
        public bool ToggleEquipment(int index)
        {
            if (CombatPaused)
                return false;
            if (!Inventory.Toggle(index))
            {
                Notify("장비를 배치할 빈 공간이 없어.");
                return false;
            }
            Player.Recalculate(Inventory);
            MarkProgressChanged(true);
            return true;
        }
        public bool PlaceEquipment(int id, int x, int y)
        {
            if (CombatPaused)
                return false;
            if (!Inventory.Place(id, x, y))
            {
                Notify(Inventory.Find(id)?.Definition.Kind == EquipmentKind.Pet && !Inventory.IsPlaced(id)
                    && Inventory.PlacedPetCount >= Inventory.PetCapacity ? "애정이 부족해 펫을 더 배치할 수 없어." : "경계 또는 다른 장비와 겹쳐 배치할 수 없어.");
                return false;
            }
            Player.Recalculate(Inventory);
            MarkProgressChanged(true);
            return true;
        }
        public bool RemoveEquipment(int id)
        {
            if (CombatPaused || !Inventory.Remove(id))
                return false;
            Player.Recalculate(Inventory);
            MarkProgressChanged(true);
            return true;
        }
        public bool DrawEquipment()
        {
            if (CombatPaused)
                return false;
            if (Gold < EquipmentCatalog.DrawPrice)
            {
                Notify($"장비 뽑기에 골드 {EquipmentCatalog.DrawPrice:N0}이 필요해.");
                return false;
            }
            EquipmentDefinition definition = EquipmentCatalog.At(Random.Range(0, EquipmentCatalog.Count));
            if (Inventory.Add(new EquipmentItem(definition)) == 0)
                return false;
            Gold -= EquipmentCatalog.DrawPrice;
            Notify($"{definition.Name} 획득! 보유 목록에서 배치해줘.");
            MarkProgressChanged(true);
            return true;
        }
        internal void RecordKill(SlimeEnemy enemy)
        {
            if (CombatPaused || !enemies.Contains(enemy))
                return;
            Kills = StageRules.Add(Kills, 1);
            Gold = StageRules.Add(Gold, enemy.GoldReward);
            Experience = StageRules.Add(Experience, enemy.ExperienceReward);
            MarkProgressChanged();
            if (enemy.IsBoss)
            {
                if (Phase == BattlePhase.BossBattle && enemy == Boss)
                {
                    lastExpansionReward = Inventory.GrantBossExpansion();
                    RequestTransition(Transition.NextStage);
                }
                return;
            }
            if (!Farming)
                return;
            StageKills = Mathf.Min(KillGoal, StageRules.Add(StageKills, 1));
            if (ProgressKills >= KillGoal)
                RequestTransition(Transition.BossIntro);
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
            if (transition == Transition.None)
                return false;
            pendingTransition = Transition.None;
            ClearBattlefield();
            if (transition == Transition.BossIntro)
            {
                Phase = BattlePhase.BossIntro;
                // Build menus and drag state remain untouched by battle transitions.
                Vector2 point = new Vector2(ArenaBounds.center.x,
                    Player.transform.position.y > ArenaBounds.center.y ? ArenaBounds.yMin + 2 : ArenaBounds.yMax - 2);
                Boss = CreateEnemy(point, Element.Neutral, true);
                normalCameraPosition = BattleCamera.transform.position;
                normalCameraSize = BattleCamera.orthographicSize;
                introElapsed = 0;
                introDuration = Mathf.Max(.1f, StageBalance.BossIntroDuration);
                if (InventoryOpen) Phase = BattlePhase.BossBattle;
                Notify($"스테이지 {Stage} · 보스 등장!");
            }
            else
            {
                if (transition == Transition.NextStage)
                {
                    Stage = StageRules.Add(Stage, 1);
                    Notify($"보스 처치! · 스테이지 {Stage} · 배낭 확장 재화 +{lastExpansionReward} (보유 {Inventory.ExpansionCredits})");
                    lastExpansionReward = 0;
                }
                else
                {
                    Notify($"스테이지 {Stage} 재시작 · 보스 도전 게이지 초기화");
                }
                StageKills = RetryKills = 0;
                Phase = BattlePhase.Farming;
                SpawnInitialEnemies();
                if (transition == Transition.RestartStage)
                {
                    ResetSkillCooldowns();
                    Debug.Log($"[HP 0 복귀 완료] stage={Stage}, phase={Phase}, HP={Player.Health}/{Player.MaxHealth}, firstKills={StageKills}, retryKills={RetryKills}, enemies={enemies.Count}", this);
                }
            }
            return true;
        }
        void SpawnInitialEnemies()
        {
            spawnTimer = Mathf.Max(.1f, SpawnInterval);
            for (int i = 0; i < Mathf.Min(6, EnemyLimit); i++)
                SpawnFromEdge();
        }
        void ClearBattlefield()
        {
            foreach (PetCompanion companion in companions.Values) companion.ResetAttack();
            ClearElementalEffects();
            CancelTargeting();
            foreach (SlimeEnemy enemy in enemies)
            {
                if (enemy == null)
                    continue;
                // 전환으로 제거한 적은 처치·보상으로 계산하지 않는다.
                RecycleEnemy(enemy);
            }
            enemies.Clear();
            Boss = null;
            for (int i = activeBullets.Count - 1; i >= 0; i--)
            {
                if (activeBullets[i] != null)
                    activeBullets[i].Despawn();
                else
                    activeBullets.RemoveAt(i);
            }
        }
        void TickBossIntro(float delta)
        {
            if (InventoryOpen)
            {
                RestoreBattleCamera();
                Phase = BattlePhase.BossBattle;
                return;
            }
            // 전투 시계만 정지한다. 전역 timeScale은 바꾸지 않아 카메라·HUD는 계속 갱신된다.
            nextBolt += delta;
            nextArea += delta;
            nextEarth += delta;
            nextWind += delta;
            nextLightning += delta;
            nextFlame += delta;
            nextElectric += delta;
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
            if (time < 1)
                return;
            RestoreBattleCamera();
            Phase = BattlePhase.BossBattle;
            Notify($"스테이지 {Stage} · 보스 전투");
        }
        void RestoreBattleCamera()
        {
            if (BattleCamera == null)
                return;
            BattleCamera.transform.position = normalCameraPosition;
            BattleCamera.orthographicSize = normalCameraSize;
        }
        void OnDisable()
        {
            SaveProgress();
            ClearElementalEffects();
            if (Phase == BattlePhase.BossIntro)
                RestoreBattleCamera();
        }

        private void OnApplicationQuit() => SaveProgress();

        private void OnProgressChanged() => MarkProgressChanged();

        public void MarkProgressChanged(bool immediate = false)
        {
            if (saveStore != null && saveStore.WritesBlocked)
            {
                return;
            }
            saveDirty = true;
            if (immediate)
            {
                SaveProgress();
            }
        }

        private bool ApplySavedProgress(PlayerSaveDto saved)
        {
            if (saved.Gold < 0 || saved.Experience < 0 || saved.Stage < 1 || saved.StageKills < 0 || saved.TotalKills < 0
                || saved.Health < 1 || !System.Enum.IsDefined(typeof(BattlePhase), saved.Phase)
                || !ValidCooldown(saved.WaterCooldown) || !ValidCooldown(saved.FireCooldown) || !ValidCooldown(saved.EarthCooldown))
            {
                return false;
            }

            var inventory = EquipmentInventory.Restore(saved.Equipment, saved.Columns, saved.Rows, saved.SchemaVersion,
                saved.UnlockedCells, saved.ExpansionCredits);
            var permanent = new PermanentProgression(gameData.Upgrades);
            permanent.Restore(saved.Upgrades, saved.SchemaVersion);
            var skills = new SkillProgression(LevelBalance, EarthAvailable);
            skills.Restore(saved.Skills, LevelBalance, Time.unscaledTime, saved.SchemaVersion);
            bool boss = saved.Phase == BattlePhase.BossIntro || saved.Phase == BattlePhase.BossBattle;
            if (boss && (skills.Choosing || saved.BossHealth < 1))
            {
                return false;
            }

            Inventory = inventory;
            Permanent = permanent;
            Skills = skills;
            Gold = saved.Gold;
            Experience = saved.Experience;
            Stage = saved.Stage;
            Kills = saved.TotalKills;
            StageKills = boss && !gameData.RestoreBossBattle ? 0 : Mathf.Min(saved.StageKills, StageBalance.Goal(Stage));
            BoltAutomatic = saved.WaterAutomatic;
            AreaAutomatic = saved.FireAutomatic;
            EarthAutomatic = saved.EarthAutomatic;
            WindAutomatic = saved.WindAutomatic;
            LightningAutomatic = saved.LightningAutomatic;
            FlameWallAutomatic = saved.FlameWallAutomatic;
            ElectricOrbAutomatic = saved.ElectricOrbAutomatic;
            ResetSkillCooldowns();
            loadedProgress = saved;
            if (saved.ContentVersion != gameData.ContentVersion)
            {
                Debug.Log("[저장] 데이터 버전 변경 · ID/단계/배치 호환 검사 후 복원", this);
            }

            return true;
        }

        private static bool ValidCooldown(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0;

        private void ResetSkillCooldowns()
        {
            // 재접속과 사망 재시작은 즉시 사용 가능하다. Awake의 미정의 시각을 더하지 않는다.
            nextBolt = nextArea = nextEarth = 0;
            pausedBolt = pausedArea = pausedEarth = 0;
            nextWind = nextLightning = pausedWind = pausedLightning = 0;
            nextFlame = nextElectric = pausedFlame = pausedElectric = 0;
        }

        private PlayerSaveDto CaptureProgress()
        {
            int stage = Stage;
            int stageKills = StageKills;
            BattlePhase phase = Phase;
            if (pendingTransition == Transition.NextStage)
            {
                stage = StageRules.Add(stage, 1);
                stageKills = 0;
                phase = BattlePhase.Farming;
            }
            else if (pendingTransition == Transition.RestartStage)
            {
                stageKills = 0;
                phase = BattlePhase.Farming;
            }
            else if (pendingTransition == Transition.BossIntro)
            {
                phase = BattlePhase.BossIntro;
            }

            return new PlayerSaveDto
            {
                ContentVersion = gameData.ContentVersion,
                Gold = Gold,
                Experience = Experience,
                Stage = stage,
                StageKills = stageKills,
                TotalKills = Kills,
                Health = Player.Health,
                Phase = phase,
                BossHealth = phase == BattlePhase.BossIntro || phase == BattlePhase.BossBattle
                    ? (Boss != null && Boss.Alive ? Boss.Health : StageBalance.Stats(stage, EnemyHealth, true).Health) : 0,
                WaterAutomatic = BoltAutomatic,
                FireAutomatic = AreaAutomatic,
                EarthAutomatic = EarthAutomatic,
                WindAutomatic = WindAutomatic,
                LightningAutomatic = LightningAutomatic,
                FlameWallAutomatic = FlameWallAutomatic,
                ElectricOrbAutomatic = ElectricOrbAutomatic,
                // 기존 저장과의 호환을 위해 필드는 유지하되 세션의 대기 시간을 넘기지 않는다.
                WaterCooldown = 0,
                FireCooldown = 0,
                EarthCooldown = 0,
                Columns = Inventory.Columns,
                Rows = Inventory.Rows,
                Equipment = Inventory.Capture(),
                UnlockedCells = Inventory.CaptureShape(),
                ExpansionCredits = Inventory.ExpansionCredits,
                Upgrades = Permanent.Capture(),
                Skills = Skills.Capture(LevelBalance, cardFocusLost ? cardFocusLostAt : Time.unscaledTime)
            };
        }

        private void SaveProgress()
        {
            if (!initialized || Player == null || saveStore == null)
            {
                return;
            }

            if (saveStore.WritesBlocked)
            {
                saveDirty = false;
                return;
            }

            bool success = saveStore.Save(CaptureProgress());
            saveDirty = !success;
            nextSave = Time.unscaledTime + 5;
            if (!success)
            {
                Debug.LogWarning("[저장] " + saveStore.LastError, this);
                Notify("자동 저장 실패 · 저장 공간과 Console을 확인하세요");
            }
        }
        public void Notify(string text)
        {
            Message = text;
            messageUntil = Time.unscaledTime + 3.5f;
        }
        public void FlashAt(Vector2 point, float radius, Color color, float duration)
        {
            StartCoroutine(Fade(Visuals.SkillShape("Impact", runtimeRoot, point,
                Vector2.one * radius * 2, color, 25), duration));
        }
        IEnumerator Fade(SpriteRenderer renderer, float duration)
        {
            Color color = renderer.color;
            float remaining = duration;
            while (remaining > 0 && renderer != null)
            {
                if (!CombatPaused)
                    remaining -= Time.deltaTime;
                renderer.color = new Color(color.r, color.g, color.b, color.a * Mathf.Max(0, remaining / duration));
                yield return null;
            }
            if (renderer != null)
                Destroy(renderer.gameObject);
        }
        void OnDestroy()
        {
            StopAllCoroutines();
            Visuals?.Dispose();
        }
    }
}
