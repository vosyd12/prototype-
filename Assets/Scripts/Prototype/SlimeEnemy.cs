using UnityEngine;

namespace MallowSpellpack
{
    public sealed class SlimeEnemy : MonoBehaviour
    {
        public Element Element
        {
            get; private set;
        }
        public ElementValues Resistance;
        public float Speed = 1.1f;
        public int ContactDamage = 9;
        public float ContactInterval = .85f;
        public float HopHeight = .45f;
        public bool IsBoss
        {
            get; private set;
        }
        public int GoldReward
        {
            get; private set;
        }
        public int ExperienceReward
        {
            get; private set;
        }
        const float BossScale = 2.2f;
        public float Radius => .38f * (IsBoss ? BossScale : 1);
        public int Health
        {
            get; private set;
        }
        public bool Alive => Health > 0 && gameObject.activeInHierarchy;
        public int MaxHealth
        {
            get; private set;
        }
        public void LoadHealth(int value) => Health = Mathf.Clamp(value, 1, MaxHealth);
        public int HitCount
        {
            get; private set;
        }
        public int ContactAttacks
        {
            get; private set;
        }
        public float VisualHeight => visual.localPosition.y;
        SpriteRenderer body;
        Transform healthFill, healthTrack, visual, shadow;
        Color color;
        float flash, healthBarHeight;
        const float Windup = .16f, Flight = .42f, Landing = .16f;
        const float Cycle = Windup + Flight + Landing;
        float hopClock, contactTimer, attackFlash;
        Vector2 hopDirection;

        public void Initialize(MallowPrototype world, Element element, int health, float speed,
            bool boss = false, int gold = 3, int experience = 5)
        {
            IsBoss = boss;
            GoldReward = gold;
            ExperienceReward = experience;
            Element = element;
            Health = MaxHealth = health;
            Speed = speed;
            if (boss)
                transform.localScale = Vector3.one * BossScale;
            healthBarHeight = boss ? .78f : .55f;
            color = PrototypeVisuals.ElementColor(element);
            hopClock = Random.value * Cycle;
            hopDirection = ((Vector2)world.Player.transform.position - (Vector2)transform.position).normalized;
            shadow = world.Visuals.Shape("Shadow", transform, new Vector3(0, -.27f, 0), new Vector2(.85f, .25f), new Color(0, 0, 0, .18f), 2).transform;
            visual = new GameObject("HoppingVisual").transform;
            visual.SetParent(transform, false);
            body = world.Visuals.Shape("Slime", visual, Vector3.zero, new Vector2(.78f, .65f), color, 10);
            for (int i = -1; i <= 1; i += 2)
                world.Visuals.Shape("Eye", visual, new Vector3(.14f * i, .05f, 0), new Vector2(.075f, .12f), new Color(.1f, .15f, .23f), 11);
            if (boss)
            {
                Color goldColor = new Color(1f, .77f, .18f);
                world.Visuals.Shape("Crown", visual, new Vector3(0, .4f, 0), new Vector2(.5f, .12f), goldColor, 12, false);
                for (int i = -1; i <= 1; i++)
                    world.Visuals.Shape("CrownTip", visual, new Vector3(i * .19f, .51f, 0), new Vector2(.12f, .2f), goldColor, 12, false);
            }
            healthTrack = world.Visuals.Shape("HealthTrack", transform, new Vector3(0, healthBarHeight, 0), new Vector2(.7f, .06f), new Color(.12f, .2f, .22f), 12, false).transform;
            healthFill = world.Visuals.Shape("Health", transform, new Vector3(0, healthBarHeight, 0), new Vector2(.7f, .06f), boss ? new Color(.95f, .35f, .3f) : new Color(.35f, .9f, .6f), 13, false).transform;
        }
        public void Tick(Vector2 player, float delta)
        {
            if (!Alive)
                return;
            contactTimer = Mathf.Max(0, contactTimer - delta);
            attackFlash = Mathf.Max(0, attackFlash - delta);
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
            flash = Mathf.Max(0, flash - delta);
            body.color = flash > 0 ? Color.white : color;
            float height = Mathf.Sin(AirProgress(hopClock) * Mathf.PI) * HopHeight;
            healthTrack.localPosition = healthFill.localPosition = new Vector3(0, healthBarHeight + height, 0);
            float squash = hopClock < Windup ? Mathf.Sin(hopClock / Windup * Mathf.PI) * .22f
                : hopClock > Windup + Flight ? Mathf.Sin((hopClock - Windup - Flight) / Landing * Mathf.PI) * .25f
                : -.12f * Mathf.Sin(AirProgress(hopClock) * Mathf.PI);
            if (flash > 0 || attackFlash > 0)
                squash += .18f;
            visual.localPosition = new Vector3(flash > 0 ? Mathf.Sin(flash * 95) * .045f : 0, height, 0);
            visual.localScale = new Vector3(1 + squash, 1 - squash, 1);
            shadow.localScale = new Vector3(.85f - height * .3f, .25f - height * .08f, 1);
        }
        static float AirProgress(float clock) => Mathf.Clamp01((clock - Windup) / Flight);
        public bool TryContactAttack(MallowPrototype world)
        {
            if (world.CombatPaused || !Alive || contactTimer > 0 || Vector2.Distance(transform.position, world.Player.transform.position) > Radius + world.Player.Radius)
                return false;
            contactTimer = Mathf.Max(.1f, ContactInterval);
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
            healthFill.localScale = new Vector3(.7f * Health / MaxHealth, .06f, 1);
            world.FlashAt(transform.position, .22f, Color.white, .13f);
            if (Health == 0)
            {
                world.RecordKill(this);
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }
    }
}
