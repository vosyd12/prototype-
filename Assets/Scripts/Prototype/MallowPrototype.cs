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
        [Min(1)] public int EnemyLimit = 45;
        [Min(1)] public int EnemyHealth = 32;
        public float EnemySpeed = 1.1f;
        public ElementValues EnemyResistance;
        [Min(.1f)] public float BoltCooldown = 2f;
        [Min(.1f)] public float AreaCooldown = 4f;
        public float BoltPower = 2f, AreaPower = 2.5f, AreaRadius = 1.8f, AreaRange = 7f;
        [Header("임시 장비 배치 한도 / 시작 장비는 검증용 지급")]
        [Min(1)] public int EquipmentCapacity = 3;

        public PrototypeVisuals Visuals { get; private set; }
        public EquipmentInventory Inventory { get; private set; }
        public PlayerAgent Player { get; private set; }
        public Camera BattleCamera { get; private set; }
        public IReadOnlyList<SlimeEnemy> Enemies => enemies;
        public int Kills { get; private set; }
        public int Gold { get; private set; }
        public int Experience { get; private set; }
        public bool AreaTargeting { get; private set; }
        public float BoltRemaining => Mathf.Max(0, nextBolt - Time.time);
        public float AreaRemaining => Mathf.Max(0, nextArea - Time.time);
        public string Message { get; private set; }
        public bool InventoryOpen => hud != null && hud.InventoryOpen;

        readonly List<SlimeEnemy> enemies = new List<SlimeEnemy>();
        readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        PrototypeHud hud;
        SpriteRenderer targetPreview;
        Transform runtimeRoot;
        float spawnTimer, nextBolt, nextArea, messageUntil;
        int spawnSide;
        Vector2 previewPoint;
        int screenWidth, screenHeight;

        void Awake()
        {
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
            Inventory = new EquipmentInventory(EquipmentCapacity);
            Inventory.Add(new EquipmentItem("수습 지팡이", 5, 0, 0));
            Inventory.Add(new EquipmentItem("포근한 망토", 0, 40, 0));
            Inventory.Add(new EquipmentItem("튼튼한 부적", 0, 0, 3));
            Inventory.Add(new EquipmentItem("물빛 장식", 2, 0, 0, Element.Water, .35f));
            Inventory.Add(new EquipmentItem("불꽃 장식", 2, 0, 0, Element.Fire, .35f));
            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(runtimeRoot, false);
            Player = playerObject.AddComponent<PlayerAgent>(); Player.Initialize(this);
            targetPreview = Visuals.Shape("AreaPreview", runtimeRoot, Vector3.zero,
                Vector2.one * (AreaRadius * 2), new Color(1, .45f, .2f, .24f), 5);
            targetPreview.gameObject.SetActive(false);
            hud = gameObject.AddComponent<PrototypeHud>(); hud.Initialize(this);
            for (int i = 0; i < 6; i++) SpawnFromEdge();
            Notify("자동 전투 중 · 스킬은 아래 버튼으로 직접 사용");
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
        }

        void Update()
        {
            if (screenWidth != Screen.width || screenHeight != Screen.height) FitViewport();
            enemies.RemoveAll(enemy => enemy == null || !enemy.Alive);
            float delta = Time.deltaTime;
            Player.Tick(this, delta);
            foreach (SlimeEnemy enemy in enemies)
            {
                enemy.Tick(Player.transform.position, delta);
                if (Vector2.Distance(enemy.transform.position, Player.transform.position) <= enemy.Radius + Player.Radius)
                    Player.ReceiveDamage(CombatRules.Damage(enemy.ContactDamage, 1, enemy.Element,
                        new ElementValues(), new ElementValues(), Player.Defense), this);
            }
            spawnTimer -= delta;
            if (spawnTimer <= 0 && enemies.Count < EnemyLimit)
            {
                spawnTimer = Mathf.Max(.1f, SpawnInterval); SpawnFromEdge();
            }
            HandleInput();
            if (Time.unscaledTime > messageUntil) Message = "";
        }

        void HandleInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame) CancelTargeting();
                if (!InventoryOpen && keyboard.digit1Key.wasPressedThisFrame) CastForward();
                if (!InventoryOpen && keyboard.digit2Key.wasPressedThisFrame) BeginAreaTargeting();
            }
            if (!AreaTargeting || InventoryOpen) return;
            Vector2 screenPoint;
            bool pressed;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                screenPoint = Touchscreen.current.primaryTouch.position.ReadValue();
                pressed = Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
            }
            else if (Mouse.current != null)
            {
                screenPoint = Mouse.current.position.ReadValue();
                pressed = Mouse.current.leftButton.wasPressedThisFrame;
                if (Mouse.current.rightButton.wasPressedThisFrame) { CancelTargeting(); return; }
            }
            else return;
            if (!BattleCamera.pixelRect.Contains(screenPoint) || PointerOverUi(screenPoint)) return;
            Vector2 worldPoint = BattleCamera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, 10));
            previewPoint = ClampAreaPoint(worldPoint);
            targetPreview.transform.position = previewPoint;
            if (pressed) CastArea(previewPoint);
        }

        bool PointerOverUi(Vector2 point)
        {
            if (EventSystem.current == null) return false;
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, uiHits);
            return uiHits.Count > 0;
        }

        public Vector2 ClampToArena(Vector2 point) => new Vector2(Mathf.Clamp(point.x, -4.65f, 4.65f), Mathf.Clamp(point.y, -6.1f, 6.5f));
        public Vector2 ClampAreaPoint(Vector2 point)
        {
            Vector2 offset = point - (Vector2)Player.transform.position;
            return ClampToArena((Vector2)Player.transform.position + Vector2.ClampMagnitude(offset, AreaRange));
        }
        public SlimeEnemy NearestEnemy(Vector2 origin)
        {
            SlimeEnemy nearest = null; float distance = float.MaxValue;
            foreach (SlimeEnemy enemy in enemies)
            {
                if (enemy == null || !enemy.Alive) continue;
                float square = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
                if (square < distance) { nearest = enemy; distance = square; }
            }
            return nearest;
        }
        void SpawnFromEdge()
        {
            // 네 변을 번갈아 사용해서 초반에도 사방 출현을 확인할 수 있다.
            Vector2 point;
            switch (spawnSide++ % 4)
            {
                case 0: point = new Vector2(-5.4f, Random.Range(-6.5f, 7f)); break;
                case 1: point = new Vector2(5.4f, Random.Range(-6.5f, 7f)); break;
                case 2: point = new Vector2(Random.Range(-5f, 5f), 7.2f); break;
                default: point = new Vector2(Random.Range(-5f, 5f), -7.2f); break;
            }
            SpawnEnemy(point, (Element)Random.Range(1, 5));
        }
        public SlimeEnemy SpawnEnemy(Vector2 point, Element element)
        {
            var go = new GameObject("Slime_" + element);
            go.transform.SetParent(runtimeRoot, false); go.transform.position = point;
            var enemy = go.AddComponent<SlimeEnemy>();
            enemy.Initialize(this, element, Mathf.Max(1, EnemyHealth), EnemySpeed);
            enemy.Resistance = EnemyResistance;
            enemies.Add(enemy); return enemy;
        }
        public void FireBolt(Vector2 direction, Element element, float power, int pierces, float speed)
        {
            var go = new GameObject("Spell_" + element);
            go.transform.SetParent(runtimeRoot, false);
            go.transform.position = Player.transform.position + (Vector3)(direction.normalized * .5f);
            go.AddComponent<SpellBolt>().Initialize(this, direction, element, power, pierces, speed);
        }
        public bool CastForward()
        {
            if (InventoryOpen || BoltRemaining > 0) return false;
            CancelTargeting(); nextBolt = Time.time + BoltCooldown;
            FireBolt(Player.Facing, Element.Water, BoltPower, 2, 11f);
            Notify("물방울 · 현재 바라보는 방향으로 발사"); return true;
        }
        public bool BeginAreaTargeting()
        {
            if (InventoryOpen || AreaRemaining > 0) return false;
            if (AreaTargeting) { CancelTargeting(); return true; }
            AreaTargeting = true;
            previewPoint = ClampAreaPoint((Vector2)Player.transform.position + Player.Facing * 2.5f);
            targetPreview.transform.position = previewPoint;
            targetPreview.gameObject.SetActive(true);
            Notify("불꽃 장판 · 전투 화면에서 시전 위치 선택 / 다시 누르면 취소"); return true;
        }
        public bool CastArea(Vector2 point)
        {
            if (!AreaTargeting || InventoryOpen || AreaRemaining > 0) return false;
            Vector2 center = ClampAreaPoint(point);
            nextArea = Time.time + AreaCooldown; CancelTargeting();
            foreach (SlimeEnemy enemy in enemies)
                if (enemy != null && enemy.Alive && Vector2.Distance(enemy.transform.position, center) <= AreaRadius + enemy.Radius)
                    enemy.TakeDamage(CombatRules.Damage(Player.Attack, AreaPower, Element.Fire,
                        Player.Bonus, enemy.Resistance), this);
            FlashAt(center, AreaRadius, new Color(1f, .4f, .12f, .6f), .55f);
            Notify("불꽃 장판 · 지정 범위 피해"); return true;
        }
        public void CancelTargeting() { AreaTargeting = false; targetPreview.gameObject.SetActive(false); }
        public bool ToggleEquipment(int index)
        {
            if (!Inventory.Toggle(index)) { Notify("장비 배치 한도가 가득 찼어. 다른 장비를 해제해줘."); return false; }
            Player.Recalculate(Inventory); return true;
        }
        public void RecordKill() { Kills++; Gold += 3; Experience += 5; }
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
