using UnityEngine;

namespace MallowSpellpack
{
    public sealed class PlayerAgent : MonoBehaviour
    {
        public int BaseAttack = 12, BaseHealth = 100, BaseDefense;
        public float MoveSpeed = 2.5f, AttackInterval = .85f, AttackRange = 3.2f;
        private readonly CharacterState state = new CharacterState();
        public int Attack => state.Stats.Attack;
        public int MaxHealth => state.Stats.MaxHealth;
        public int Defense => state.Stats.Defense;
        public int Health => state.Health;
        public CharacterStatsDto Stats => state.Stats;
        private PermanentProgression permanent;
        public int Revivals
        {
            get; private set;
        }
        public int HitCount
        {
            get; private set;
        }
        public bool IsHurt => hurtTimer > 0;
        public ElementValues Bonus
        {
            get; private set;
        }
        public Vector2 Facing { get; private set; } = Vector2.up;
        public float Radius => .4f;
        float attackTimer, hurtTimer;
        SpriteRenderer body;
        Transform facingMarker;

        public void Initialize(MallowPrototype world)
        {
            world.Visuals.ActorShape("Shadow", transform, new Vector3(0, -.4f, 0), new Vector2(.9f, .25f), new Color(0, 0, 0, .16f), 3);
            body = world.Visuals.ActorShape("Robe", transform, Vector3.zero, new Vector2(.85f, .95f), new Color(.32f, .35f, .8f), 20);
            world.Visuals.ActorShape("Face", transform, new Vector3(0, .16f, 0), new Vector2(.52f, .48f), new Color(1f, .85f, .69f), 21);
            for (int i = -1; i <= 1; i += 2)
                world.Visuals.ActorShape("Eye", transform, new Vector3(i * .11f, .19f, 0), new Vector2(.06f, .1f), new Color(.12f, .15f, .28f), 22);
            facingMarker = world.Visuals.ActorShape("Facing", transform, Vector3.up * .8f, new Vector2(.13f, .3f), new Color(.98f, .76f, .2f), 23, false).transform;
            permanent = world.Permanent;
            Recalculate(world.Inventory);
            state.SetHealth(MaxHealth);
        }
        public void Recalculate(EquipmentInventory inventory)
        {
            DamageMultiplier = inventory.AttackDamageMultiplier;
            inventory.Stats(out _, out _, out _, out ElementValues bonus);
            Bonus = bonus;
            state.SetStats(CalculateStats(inventory));
            DamageMultiplier = 1 + (inventory.AttackDamageMultiplier - 1) * (1 + Stats.SynergyPercent / 100f);
            inventory.SetPetCapacity(Stats.PetCapacity);
        }

        public CharacterStatsDto CalculateStats(EquipmentInventory inventory, UpgradeStat preview = UpgradeStat.Attack)
        {
            inventory.Stats(out int attack, out int health, out int defense, out ElementValues bonus);
            CharacterStatsDto investment = permanent == null ? default : permanent.BonusStats;
            CharacterStatsDto stats = GameData.Current.Player;
            stats.PhysicalMinimum = Sum(stats.PhysicalMinimum, attack, investment.Attack);
            stats.PhysicalMaximum = Sum(stats.PhysicalMaximum, attack, investment.Attack);
            stats.MagicalMinimum = Sum(stats.MagicalMinimum, attack, investment.Attack);
            stats.MagicalMaximum = Sum(stats.MagicalMaximum, attack, investment.Attack);
            stats.MaxHealth = Sum(BaseHealth, health, investment.MaxHealth);
            stats.PhysicalDefense = Sum(stats.PhysicalDefense, defense, investment.Defense);
            stats.MagicalDefense = Sum(stats.MagicalDefense, defense, investment.Defense);
            inventory.ApplyBuildStats(ref stats);
            return permanent == null ? AttributeStats.Normalize(stats) : permanent.Apply(stats, preview);
        }

        public AttackSnapshot Snapshot(DamageType type) => AttackSnapshot.Capture(Stats, type);

        private static int Sum(int basis, int equipment, int investment)
        {
            return (int)System.Math.Min(int.MaxValue, System.Math.Max(0, (long)basis + equipment + investment));
        }

        public float DamageMultiplier { get; private set; } = 1;

        public void RestoreHealth(int amount) => state.RestoreHealth(amount);
        public void PreserveHealthRatio(int oldHealth, int oldMaximum)
        {
            int health = (int)((long)Mathf.Max(0, oldHealth) * MaxHealth / Mathf.Max(1, oldMaximum));
            state.SetHealth(oldHealth > 0 ? Mathf.Max(1, health) : 0);
        }
        public void LoadHealth(int value) => state.SetHealth(Mathf.Max(1, value));
        public void Tick(MallowPrototype world, float delta)
        {
            if (world.CombatPaused)
                return;
            attackTimer -= delta;
            hurtTimer -= delta;
            SlimeEnemy target = world.NearestEnemy(transform.position);
            if (target != null)
            {
                Vector2 toTarget = target.transform.position - transform.position;
                float distance = toTarget.magnitude;
                if (distance > .01f)
                    Facing = toTarget / distance;
                Vector2 movement;
                if (distance > 2.3f)
                    movement = Facing;
                else if (distance < 1.5f)
                    movement = -Facing;
                else
                    movement = new Vector2(-Facing.y, Facing.x) * .45f;
                Vector2 next = (Vector2)transform.position + movement * (MoveSpeed * (1 + Stats.MoveSpeedPercent / 100f) * delta);
                transform.position = world.ClampToArena(next);
                if (distance <= AttackRange && attackTimer <= 0)
                {
                    attackTimer = AttackInterval / (1 + Stats.AttackSpeedPercent / 100f);
                    world.FireBolt(Facing, Element.Neutral, .65f, 0, 9f);
                }
            }
            facingMarker.localPosition = Facing * .8f;
            facingMarker.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(Facing.y, Facing.x) * Mathf.Rad2Deg - 90);
            body.color = hurtTimer > 0 ? new Color(.85f, .65f, 1f) : new Color(.32f, .35f, .8f);
            float recoil = hurtTimer > 0 ? Mathf.Sin(hurtTimer * 35) * .055f : 0;
            body.transform.localScale = new Vector3(.85f + recoil, .95f - recoil, 1);
        }
        public bool ReceiveDamage(int damage, MallowPrototype world)
        {
            if (world.CombatPaused || hurtTimer > 0 || damage <= 0)
                return false;
            state.SetHealth(Mathf.Max(0, Health - damage));
            hurtTimer = .6f;
            world.MarkProgressChanged();
            HitCount++;
            world.FlashAt(transform.position, .48f, new Color(1f, .3f, .35f, .55f), .16f);
            if (Health == 0)
                HandleHealthDepleted(world);
            return true;
        }
        void HandleHealthDepleted(MallowPrototype world)
        {
            state.SetHealth(MaxHealth);
            Revivals++;
            hurtTimer = 1f;
            world.OnPlayerRevived();
            world.FlashAt(transform.position, 1.1f, new Color(.6f, 1f, .85f, .7f), .4f);
        }
    }
}
