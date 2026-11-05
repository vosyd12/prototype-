using UnityEngine;

namespace MallowSpellpack
{
    // 적과 공격 데이터/모션을 공유하되 체력과 적의 플레이어 공격 처리는 갖지 않는다.
    public sealed class PetCompanion : MonoBehaviour
    {
        private const float AcquireRange = 3.5f, BodyScale = .85f;
        private float attackInterval = 1.5f;
        private bool goblin;
        private Transform weapon;
        private MallowPrototype owner;
        private EnemyAttackDto attack;
        private Transform visual, shadow, mouth;
        private SlimeEnemy target;
        private ulong targetSpawn;
        private int itemId;
        private AttackSnapshot damage;
        private float stateClock, cooldown, idleClock, fedClock;
        private Vector2 leapFrom, leapTarget;
        private EnemyActionState state;
        private bool foodRequested;
        public bool FoodRequested
        {
            get => foodRequested;
            set
            {
                foodRequested = value;
                if (mouth != null)
                    DrawMouth();
            }
        }

        public void Initialize(MallowPrototype world, EnemyAttackDto attackDefinition, EquipmentDefinition definition = null)
        {
            owner = world;
            attack = attackDefinition;
            goblin = definition != null && definition.PetAppearance == PetAppearance.Goblin;
            attackInterval = definition == null ? 1.5f : definition.PetAttackInterval;
            if (goblin)
                attack = new EnemyAttackDto { Windup = .25f, Flight = .18f, Recovery = .3f, HitRadius = .65f, Height = 0 };
            transform.localScale = Vector3.one * BodyScale;
            shadow = world.Visuals.ActorShape("Shadow", transform, new Vector3(0, -.27f),
                new Vector2(.85f, .25f), new Color(0, 0, 0, .18f), 18).transform;
            visual = new GameObject("HoppingVisual").transform;
            visual.SetParent(transform, false);
            if (goblin)
            {
                Color skin = new Color(.48f, .74f, .31f);
                world.Visuals.ActorShape("Tunic", visual, new Vector3(0, -.12f), new Vector2(.48f, .48f), new Color(.55f, .32f, .21f), 19);
                world.Visuals.ActorShape("GoblinHead", visual, new Vector3(0, .18f), new Vector2(.57f, .49f), skin, 20);
                for (int side = -1; side <= 1; side += 2)
                {
                    world.Visuals.ActorShape("Ear", visual, new Vector3(side * .33f, .24f), new Vector2(.3f, .13f), skin, 19);
                    world.Visuals.ActorShape("Foot", visual, new Vector3(side * .14f, -.38f), new Vector2(.16f, .13f), new Color(.3f, .22f, .18f), 19);
                }
                weapon = new GameObject("ClubSwing").transform;
                weapon.SetParent(visual, false);
                weapon.localPosition = new Vector3(.35f, -.03f);
                world.Visuals.ActorShape("ClubHandle", weapon, new Vector3(0, .14f), new Vector2(.09f, .34f), new Color(.4f, .23f, .13f), 22, false);
                world.Visuals.ActorShape("ClubHead", weapon, new Vector3(0, .36f), new Vector2(.22f, .3f), new Color(.65f, .44f, .24f), 22);
            }
            else
                world.Visuals.ActorShape("PetSlime", visual, Vector3.zero, new Vector2(.78f, .65f), new Color(1f, .53f, .72f), 19);
            for (int i = -1; i <= 1; i += 2)
                world.Visuals.ActorShape("Eye", visual, new Vector3(.14f * i, goblin ? .23f : .05f),
                    new Vector2(.075f, .12f), PrototypeUi.Ink, 21);
            mouth = world.Visuals.ActorShape("HungryMouth", visual, new Vector3(0, goblin ? .07f : -.13f),
                new Vector2(.18f, .12f), new Color(.22f, .1f, .16f), 21).transform;
            world.Visuals.ActorShape("Tongue", mouth, new Vector3(0, -.17f),
                new Vector2(.7f, .35f), new Color(1, .54f, .62f), 22);
            gameObject.SetActive(false);
        }

        public int FormationIndex { get; set; }
        private Vector2 FollowOffset => new Vector2((FormationIndex % 3 - 1) * .8f, -.7f - FormationIndex / 3 * .7f);
        public void Bind(int id) { itemId = id; ResetAttack(); }

        public void ResetAttack()
        {
            target = null;
            targetSpawn = 0;
            stateClock = cooldown = idleClock = 0;
            state = EnemyActionState.Pursuit;
            if (owner != null && owner.Player != null)
                transform.position = owner.ClampToArena((Vector2)owner.Player.transform.position + FollowOffset);
            if (visual != null)
                Draw();
        }

        public void Fed(int petId)
        {
            if (petId == itemId)
                fedClock = .5f;
        }

        public void Tick(float delta)
        {
            gameObject.SetActive(itemId != 0);
            if (itemId == 0 || owner.CombatPaused || delta <= 0)
                return;
            cooldown = Mathf.Max(0, cooldown - delta);
            fedClock = Mathf.Max(0, fedClock - delta);
            float remaining = delta;
            while (remaining > 0 && !owner.CombatPaused)
            {
                if (state == EnemyActionState.Pursuit)
                {
                    SlimeEnemy nearest = owner.NearestEnemy(transform.position);
                    bool approach = goblin && cooldown <= 0 && nearest != null
                        && Vector2.Distance(transform.position, nearest.transform.position) <= AcquireRange;
                    float approachAngle = FormationIndex * 2.399963f;
                    Vector2 meleeOffset = new Vector2(Mathf.Cos(approachAngle), Mathf.Sin(approachAngle))
                        * (approach ? nearest.Radius + .35f : 0);
                    Vector2 desired = approach ? owner.ClampToArena((Vector2)nearest.transform.position + meleeOffset)
                        : owner.ClampToArena((Vector2)owner.Player.transform.position + FollowOffset);
                    transform.position = Vector2.MoveTowards(transform.position, desired, remaining * 4);
                    idleClock += remaining;
                    if (cooldown > 0 || nearest == null
                        || Vector2.Distance(transform.position, nearest.transform.position) > (goblin ? .65f + nearest.Radius : AcquireRange))
                        break;
                    target = nearest;
                    targetSpawn = nearest.SpawnId;
                    damage = owner.Player.Snapshot(DamageType.Physical);
                    damage.Minimum = owner.Inventory.PetAttack(damage.Minimum, itemId);
                    damage.Maximum = owner.Inventory.PetAttack(damage.Maximum, itemId);
                    damage.Minimum = AttributeStats.Clamp(damage.Minimum * (1 + owner.Player.Stats.PetDamagePercent / 100d));
                    damage.Maximum = AttributeStats.Clamp(damage.Maximum * (1 + owner.Player.Stats.PetDamagePercent / 100d));
                    cooldown = attackInterval;
                    state = EnemyActionState.Windup;
                    stateClock = 0;
                }
                float duration = state == EnemyActionState.Windup ? attack.Windup
                    : state == EnemyActionState.Airborne ? attack.Flight : attack.Recovery;
                float step = Mathf.Min(remaining, Mathf.Max(0, duration - stateClock));
                stateClock += step;
                remaining -= step;
                if (state == EnemyActionState.Airborne && !goblin)
                    transform.position = Vector2.Lerp(leapFrom, leapTarget, Mathf.Clamp01(stateClock / attack.Flight));
                if (stateClock < duration)
                    break;
                stateClock = 0;
                if (state == EnemyActionState.Windup)
                {
                    if (!ValidTarget())
                    {
                        state = EnemyActionState.Recovery;
                        continue;
                    }
                    leapFrom = transform.position;
                    leapTarget = target.transform.position;
                    state = EnemyActionState.Airborne;
                }
                else if (state == EnemyActionState.Airborne)
                {
                    state = EnemyActionState.Recovery;
                    if (ValidTarget() && Vector2.Distance(transform.position, target.transform.position) <= attack.HitRadius + target.Radius)
                    {
                        target.TakeDamage(CombatRules.Damage(damage, 1, Element.Neutral,
                            new ElementValues(), target.Resistance), owner);
                        owner.FlashAt(transform.position, .35f, goblin ? new Color(1, .8f, .4f) : new Color(1, .65f, .8f), .15f);
                    }
                    target = null;
                }
                else
                    state = EnemyActionState.Pursuit;
            }
            Draw();
        }

        private bool ValidTarget() => target != null && target.Alive && target.SpawnId == targetSpawn;

        private SlimeElasticVisual elasticVisual;
        private void Draw()
        {
            if (goblin)
            {
                float swing = state == EnemyActionState.Windup ? Mathf.Lerp(0, 65, stateClock / attack.Windup)
                    : state == EnemyActionState.Airborne ? Mathf.Lerp(65, -85, stateClock / attack.Flight)
                    : state == EnemyActionState.Recovery ? Mathf.Lerp(-85, 0, stateClock / attack.Recovery) : 0;
                visual.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(idleClock * 8)) * .035f);
                weapon.localRotation = Quaternion.Euler(0, 0, swing);
                DrawMouth();
                return;
            }
            float height, squash;
            if (state == EnemyActionState.Pursuit)
            {
                float hop = Mathf.Abs(Mathf.Sin(idleClock * 6));
                height = hop * .16f;
                squash = -.12f * hop;
            }
            else
            {
                float duration = state == EnemyActionState.Windup ? attack.Windup
                    : state == EnemyActionState.Airborne ? attack.Flight : attack.Recovery;
                SlimeMotion.SampleAttack(state, stateClock / duration, attack.Height / BodyScale, out height, out squash);
            }
            float phase = state == EnemyActionState.Airborne ? Mathf.Clamp01(stateClock / attack.Flight)
                : state == EnemyActionState.Recovery ? 1 - Mathf.Clamp01(stateClock / attack.Recovery) : 0;
            float angle = FormationIndex * 2.399963f;
            Vector2 separation = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (.32f + FormationIndex / 8 * .2f) * phase;
            visual.localPosition = new Vector3(separation.x, height + separation.y);
            shadow.localPosition = new Vector3(separation.x, -.27f + separation.y);

            visual.localScale = Vector3.one;
            if (elasticVisual == null) elasticVisual = new SlimeElasticVisual(visual);
            elasticVisual.Apply(squash);
            shadow.localScale = new Vector3(Mathf.Max(.25f, .85f - height * .3f), Mathf.Max(.08f, .25f - height * .08f), 1);
            DrawMouth();
        }

        private void DrawMouth()
        {
            float open = FoodRequested ? .16f + .025f * Mathf.Sin(Time.unscaledTime * 8) : fedClock > 0 ? .08f : .025f;
            mouth.localScale = new Vector3(.18f, open, 1);
        }
    }
}
