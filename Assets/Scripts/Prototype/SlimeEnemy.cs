using UnityEngine;

namespace MallowSpellpack
{
    public enum EnemyActionState { Pursuit, Windup, Airborne, Recovery }

    public sealed class SlimeEnemy : MonoBehaviour
    {
        public Element Element { get; private set; }
        public ElementValues Resistance;
        public float Speed = 1.1f;
        public int ContactDamage = 9;
        // 이전 씬/검사 코드의 직렬화 호환용. 실제 공격 주기는 공유 공격 데이터로 정한다.
        public float ContactInterval = .85f;
        public float HopHeight = .45f;
        public bool IsBoss { get; private set; }
        public int GoldReward { get; private set; }
        public int ExperienceReward { get; private set; }
        public string DefinitionId { get; private set; }
        public ulong SpawnId { get; private set; }
        public bool InPool { get; private set; }
        public EnemyActionState ActionState { get; private set; }
        public float Radius { get; private set; } = .38f;
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public float HealthRatio => MaxHealth > 0 ? Mathf.Clamp01((float)Health / MaxHealth) : 0;
        public bool Alive => Health > 0 && gameObject.activeInHierarchy;
        public int HitCount { get; private set; }
        public int ContactAttacks { get; private set; }
        public float VisualHeight => visual.localPosition.y;
        public void LoadHealth(int value)
        {
            Health = Mathf.Clamp(value, 1, MaxHealth);
            UpdateHealthBar(visual != null ? visual.localPosition.y : 0);
        }

        private const float BossScale = 2.2f;
        private const float Windup = .16f, Flight = .42f, Landing = .16f;
        private const float Cycle = Windup + Flight + Landing;
        private MallowPrototype owner;
        private EnemyAttackDto attack;
        private SpriteRenderer body, attackMark, impact;
        private Transform healthFill, healthTrack, visual, shadow;
        private Color color;
        private float flash, healthBarHeight, scale = 1;
        private float hopClock, attackFlash, stateClock, impactClock;
        private Vector2 hopDirection, leapFrom, leapTarget;
        private float AttackScale => IsBoss ? BossScale : 1;
        private float AttackHitRadius => attack.HitRadius * AttackScale;

        public void BuildVisuals(MallowPrototype world, bool boss, string id)
        {
            if (visual != null)
                return;
            shadow = world.Visuals.Shape("Shadow", transform, new Vector3(0, -.27f, 0),
                new Vector2(.85f, .25f), new Color(0, 0, 0, .18f), 2).transform;
            visual = new GameObject("HoppingVisual").transform;
            visual.SetParent(transform, false);
            body = world.Visuals.Shape("Slime", visual, Vector3.zero, new Vector2(.78f, .65f), Color.white, 10);
            for (int i = -1; i <= 1; i += 2)
                world.Visuals.Shape("Eye", visual, new Vector3(.14f * i, .05f, 0),
                    new Vector2(.075f, .12f), new Color(.1f, .15f, .23f), 11);
            if (id == "swarm_slime")
                for (int i = -1; i <= 1; i += 2)
                    world.Visuals.Shape("SmallTip", visual, new Vector3(.22f * i, .28f, 0),
                        new Vector2(.12f, .22f), new Color(.85f, 1, .9f), 9);
            if (id == "heavy_slime")
            {
                world.Visuals.Shape("HeavyBand", visual, new Vector3(0, -.07f, 0),
                    new Vector2(.76f, .14f), new Color(.2f, .27f, .35f), 11, false);
                world.Visuals.Shape("HeavyPlate", visual, new Vector3(0, .26f, 0),
                    new Vector2(.3f, .13f), new Color(.73f, .8f, .85f), 11, false);
            }
            if (boss)
            {
                Color gold = new Color(1f, .77f, .18f);
                world.Visuals.Shape("Crown", visual, new Vector3(0, .4f, 0), new Vector2(.5f, .12f), gold, 12, false);
                for (int i = -1; i <= 1; i++)
                    world.Visuals.Shape("CrownTip", visual, new Vector3(i * .19f, .51f, 0),
                        new Vector2(.12f, .2f), gold, 12, false);
            }
            healthTrack = world.Visuals.Shape("HealthTrack", transform, Vector3.zero, new Vector2(.7f, .06f),
                new Color(.12f, .2f, .22f), 12, false).transform;
            healthFill = world.Visuals.Shape("Health", transform, Vector3.zero, new Vector2(.7f, .06f),
                boss ? new Color(.95f, .35f, .3f) : new Color(.35f, .9f, .6f), 13, false).transform;
            attackMark = world.Visuals.Shape("AttackMark", transform, Vector3.zero, Vector2.one,
                new Color(1, .2f, .08f, .18f), 3);
            impact = world.Visuals.Shape("LandingImpact", transform, Vector3.zero, Vector2.one,
                new Color(1, .8f, .3f, .3f), 4);
            attackMark.gameObject.SetActive(false);
            impact.gameObject.SetActive(false);
        }

        public void Initialize(MallowPrototype world, Element element, int health, float speed,
            bool boss = false, int gold = 3, int experience = 10, EnemyDefinitionDto definition = null,
            EnemyAttackDto attackDefinition = null, ulong spawnId = 0)
        {
            owner = world;
            IsBoss = boss;
            DefinitionId = boss ? "boss" : definition.Id;
            SpawnId = spawnId;
            InPool = false;
            attack = attackDefinition;
            GoldReward = gold;
            ExperienceReward = experience;
            Element = element;
            Health = MaxHealth = health;
            Speed = speed;
            scale = boss ? BossScale : definition.Scale;
            Radius = boss ? .38f * BossScale : definition.Radius;
            HopHeight = boss ? .45f : definition.HopHeight;
            transform.localScale = Vector3.one * scale;
            BuildVisuals(world, boss, DefinitionId);
            healthBarHeight = boss ? .78f : .55f;
            color = PrototypeVisuals.ElementColor(element);
            body.color = color;
            flash = attackFlash = stateClock = impactClock = 0;
            ContactInterval = .85f;
            HitCount = ContactAttacks = 0;
            ActionState = EnemyActionState.Pursuit;
            hopClock = Random.value * Cycle;
            hopDirection = ((Vector2)world.Player.transform.position - (Vector2)transform.position).normalized;
            leapFrom = leapTarget = transform.position;
            healthFill.localScale = new Vector3(.7f, .06f, 1);
            attackMark.gameObject.SetActive(false);
            impact.gameObject.SetActive(false);
            Draw(0, 0);
        }

        public void ReturnToPool()
        {
            InPool = true;
            Health = 0;
            ActionState = EnemyActionState.Pursuit;
            attack = null;
            stateClock = hopClock = flash = attackFlash = impactClock = 0;
            leapFrom = leapTarget = hopDirection = Vector2.zero;
            Resistance = new ElementValues();
            if (visual != null)
            {
                attackMark.gameObject.SetActive(false);
                impact.gameObject.SetActive(false);
                Draw(0, 0);
            }
            gameObject.SetActive(false);
        }

        public void Tick(Vector2 player, float delta)
        {
            if (!Alive || owner == null || owner.CombatPaused || delta <= 0)
                return;
            attackFlash = Mathf.Max(0, attackFlash - delta);
            flash = Mathf.Max(0, flash - delta);
            impactClock = Mathf.Max(0, impactClock - delta);
            float remaining = delta;
            // 상태 경계마다 시간을 소비해 낮은 프레임에서도 착지 판정은 한 번만 실행한다.
            while (remaining > 0 && Alive && !owner.CombatPaused)
            {
                if (ActionState == EnemyActionState.Pursuit)
                {
                    if (Vector2.Distance(transform.position, player) > attack.TriggerRange * AttackScale + owner.Player.Radius)
                    {
                        TickHop(player, remaining);
                        if (Vector2.Distance(transform.position, player) > attack.TriggerRange * AttackScale + owner.Player.Radius)
                            break;
                        remaining = 0;
                    }
                    ActionState = EnemyActionState.Windup;
                    stateClock = 0;
                    hopClock = 0;
                }
                float duration = ActionState == EnemyActionState.Windup ? attack.Windup
                    : ActionState == EnemyActionState.Airborne ? attack.Flight : attack.Recovery;
                float step = Mathf.Min(remaining, duration - stateClock);
                stateClock += step;
                remaining -= step;
                if (ActionState == EnemyActionState.Airborne)
                    transform.position = Vector2.Lerp(leapFrom, leapTarget, Mathf.Clamp01(stateClock / attack.Flight));
                if (stateClock < duration)
                    break;
                stateClock = 0;
                if (ActionState == EnemyActionState.Windup)
                {
                    leapFrom = transform.position;
                    leapTarget = player;
                    ActionState = EnemyActionState.Airborne;
                }
                else if (ActionState == EnemyActionState.Airborne)
                {
                    ActionState = EnemyActionState.Recovery;
                    impactClock = .22f;
                    if (Vector2.Distance(transform.position, owner.Player.transform.position) <= AttackHitRadius + owner.Player.Radius)
                        ApplyAttack(owner);
                }
                else
                    ActionState = EnemyActionState.Pursuit;
            }
            if (ActionState == EnemyActionState.Pursuit)
                DrawHop();
            else
            {
                float phase = ActionState == EnemyActionState.Windup ? stateClock / attack.Windup
                    : ActionState == EnemyActionState.Airborne ? stateClock / attack.Flight : stateClock / attack.Recovery;
                SlimeMotion.SampleAttack(ActionState, phase, attack.Height * AttackScale / scale,
                    out float height, out float squash);
                Draw(height, squash);
            }
            bool telegraph = ActionState == EnemyActionState.Windup || ActionState == EnemyActionState.Airborne;
            attackMark.gameObject.SetActive(telegraph);
            if (telegraph)
            {
                Vector2 target = ActionState == EnemyActionState.Windup ? player : leapTarget;
                attackMark.transform.position = target;
                attackMark.transform.localScale = Vector3.one * (AttackHitRadius * 2 / scale);
            }
            impact.gameObject.SetActive(impactClock > 0);
            if (impactClock > 0)
            {
                impact.transform.localScale = Vector3.one * (AttackHitRadius * 2 / scale * (1.4f - impactClock));
                impact.color = new Color(1, .8f, .3f, impactClock * 1.5f);
            }
        }

        private void TickHop(Vector2 player, float delta)
        {
            float remaining = delta;
            while (remaining > 0)
            {
                float step = Mathf.Min(remaining, Cycle - hopClock);
                float next = hopClock + step;
                if (hopClock <= Windup && next > Windup)
                    hopDirection = (player - (Vector2)transform.position).normalized;
                float travel = AirProgress(next) - AirProgress(hopClock);
                float distance = Vector2.Distance(transform.position, player);
                transform.position += (Vector3)(hopDirection * Mathf.Min(distance, Mathf.Max(0, Speed) * Cycle * travel));
                remaining -= step;
                hopClock = next >= Cycle ? 0 : next;
            }
        }

        private void DrawHop()
        {
            float height = Mathf.Sin(AirProgress(hopClock) * Mathf.PI) * HopHeight;
            float squash = hopClock < Windup ? Mathf.Sin(hopClock / Windup * Mathf.PI) * .22f
                : hopClock > Windup + Flight ? Mathf.Sin((hopClock - Windup - Flight) / Landing * Mathf.PI) * .25f
                : -.12f * Mathf.Sin(AirProgress(hopClock) * Mathf.PI);
            Draw(height, squash);
        }

        private void Draw(float height, float squash)
        {
            body.color = flash > 0 ? Color.white : color;
            UpdateHealthBar(height);
            if (flash > 0 || attackFlash > 0)
                squash += .18f;
            visual.localPosition = new Vector3(flash > 0 ? Mathf.Sin(flash * 95) * .045f : 0, height, 0);
            visual.localScale = new Vector3(1 + squash, 1 - squash, 1);
            shadow.localScale = new Vector3(Mathf.Max(.25f, .85f - height * .3f), Mathf.Max(.08f, .25f - height * .08f), 1);
        }

        private static float AirProgress(float clock) => Mathf.Clamp01((clock - Windup) / Flight);

        private void UpdateHealthBar(float height)
        {
            if (healthFill == null)
                return;
            float ratio = HealthRatio;
            healthTrack.localPosition = new Vector3(0, healthBarHeight + height, 0);
            healthFill.localPosition = new Vector3(0, healthBarHeight + height, 0);
            healthFill.localScale = new Vector3(.7f * ratio, .06f, 1);
        }

        // 기존 호출부 호환용. 일반 적/보스 모두 Tick의 착지 순간에만 타격한다.
        public bool TryContactAttack(MallowPrototype world) => false;

        private bool ApplyAttack(MallowPrototype world)
        {
            bool hit = world.Player.ReceiveDamage(CombatRules.Damage(ContactDamage, 1, Element,
                new ElementValues(), new ElementValues(), world.Player.Defense), world);
            if (hit)
            {
                ContactAttacks++;
                attackFlash = .15f;
            }
            return hit;
        }

        public void TakeDamage(int damage, MallowPrototype world)
        {
            if (world.CombatPaused || !Alive || damage <= 0)
                return;
            Health = Mathf.Max(0, Health - damage);
            flash = .12f;
            HitCount++;
            UpdateHealthBar(visual.localPosition.y);
            world.FlashAt(transform.position, .22f, Color.white, .13f);
            if (Health == 0)
            {
                world.RecordKill(this);
                // 순회 중 목록 변경과 즉시 재사용을 막고 다음 회수 경계까지 비활성으로 둔다.
                attackMark.gameObject.SetActive(false);
                impact.gameObject.SetActive(false);
                gameObject.SetActive(false);
            }
        }
    }
}
