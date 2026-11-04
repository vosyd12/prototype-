using UnityEngine;

namespace MallowSpellpack
{
    public sealed class SpellBolt : MonoBehaviour
    {
        [Min(.01f)] public float Lifetime = 1.6f;
        [Min(.01f)] public float HitRadius = .16f;
        MallowPrototype world;
        Vector2 direction;
        float speed, life, hitRadius;
        AttackSnapshot damageAttack;
        int pierces;
        float power;
        float dischargeRadius, visualSize;
        Element element;
        ElementValues bonus;
        SpriteRenderer glow, core, electricAura;
        bool flying;
        readonly System.Collections.Generic.HashSet<ulong> hit = new System.Collections.Generic.HashSet<ulong>();
        public void Initialize(MallowPrototype owner, Vector2 heading, Element attribute, float multiplier, int penetration,
            float velocity, float sizeMultiplier = 1, float maximumDistance = 0, float electricRadius = 0)
        {
            world = owner;
            direction = heading.normalized;
            element = attribute;
            power = multiplier * world.Player.DamageMultiplier;
            pierces = penetration;
            speed = velocity;
            life = maximumDistance > 0 ? maximumDistance / Mathf.Max(.01f, speed) : Lifetime;
            hit.Clear();
            dischargeRadius = electricRadius;
            sizeMultiplier = Mathf.Max(.1f, sizeMultiplier);
            visualSize = sizeMultiplier;
            transform.localScale = Vector3.one * sizeMultiplier;
            flying = true;
            hitRadius = HitRadius * Mathf.Max(.1f, sizeMultiplier);
            damageAttack = world.Player.Snapshot(DamageType.Magical);
            bonus = world.Player.Bonus;
            if (glow == null)
            {
                glow = world.Visuals.SkillShape("Glow", transform, Vector3.zero, new Vector2(.33f, .33f), Color.white, 30);
                core = world.Visuals.SkillShape("Core", transform, Vector3.zero, new Vector2(.13f, .13f), Color.white, 31);
            }
            glow.color = PrototypeVisuals.ElementColor(element);
            if (dischargeRadius > 0)
            {
                glow.color = new Color(.18f, .68f, 1f);
                if (electricAura == null)
                    electricAura = world.Visuals.SkillShape("ElectricAura", transform, Vector3.zero, Vector2.one,
                        new Color(.15f, .65f, 1, .1f), 29);
            }
            if (electricAura != null)
            {
                electricAura.gameObject.SetActive(dischargeRadius > 0);
                electricAura.transform.localScale = Vector2.one * dischargeRadius * 2 / sizeMultiplier;
            }
            glow.transform.localScale = Vector2.one * (.33f);
            core.transform.localScale = Vector2.one * (.13f);
        }
        void Update() => Tick(Time.deltaTime);

        public void SetDamageSnapshot(int attack, float multiplier, ElementValues elementalBonus)
        {
            damageAttack = new AttackSnapshot { Minimum = attack, Maximum = attack, CriticalDamage = 150 };
            power = multiplier;
            bonus = elementalBonus;
        }
        public void Tick(float delta)
        {
            if (!flying)
                return;
            if (world == null)
            {
                Destroy(gameObject);
                return;
            }
            if (world.CombatPaused)
                return;
            Vector2 from = transform.position;
            Vector2 to = from + direction * (speed * Mathf.Min(delta, life));
            transform.position = to;
            if (dischargeRadius > 0)
            {
                Vector2 segment = to - from;
                float square = segment.sqrMagnitude;
                foreach (SlimeEnemy enemy in world.Enemies)
                {
                    if (world.CombatPaused)
                        break;
                    if (enemy == null || !enemy.Alive || hit.Contains(enemy.SpawnId))
                        continue;
                    Vector2 target = enemy.transform.position;
                    float t = square > .000001f ? Mathf.Clamp01(Vector2.Dot(target - from, segment) / square) : 0;
                    Vector2 closest = from + segment * t;
                    float radius = dischargeRadius + enemy.Radius;
                    if ((target - closest).sqrMagnitude > radius * radius)
                        continue;
                    hit.Add(enemy.SpawnId);
                    world.ShowElectricDischarge(closest, target, visualSize);
                    enemy.TakeDamage(CombatRules.Damage(damageAttack, power, element, bonus, enemy.Resistance), world);
                }
                life -= delta;
                if (life <= 0)
                    Recycle();
                return;
            }
            // 선분-원 교차를 가까운 순서로 처리하여 빠른 탄환과 관통을 판정한다.
            while (flying && !world.CombatPaused)
            {
                SlimeEnemy nearest = null;
                float nearestDistance = float.MaxValue;
                Vector2 segment = to - from;
                float length = segment.magnitude;
                Vector2 heading = length > 0 ? segment / length : Vector2.zero;
                foreach (SlimeEnemy enemy in world.Enemies)
                {
                    if (enemy == null || !enemy.Alive || hit.Contains(enemy.SpawnId))
                        continue;
                    Vector2 offset = (Vector2)enemy.transform.position - from;
                    float radius = enemy.Radius + hitRadius;
                    float projection = Vector2.Dot(offset, heading);
                    float perpendicular = Mathf.Max(0, offset.sqrMagnitude - projection * projection);
                    if (perpendicular > radius * radius)
                        continue;
                    float halfChord = Mathf.Sqrt(radius * radius - perpendicular);
                    float entry = Mathf.Max(0, projection - halfChord);
                    if (projection + halfChord < 0 || entry > length || entry >= nearestDistance)
                        continue;
                    nearest = enemy;
                    nearestDistance = entry;
                }
                if (nearest == null)
                    break;
                hit.Add(nearest.SpawnId);
                nearest.TakeDamage(CombatRules.Damage(damageAttack, power, element, bonus, nearest.Resistance), world);
                if (pierces-- <= 0)
                {
                    Recycle();
                    return;
                }
            }
            life -= delta;
            if (life <= 0)
                Recycle();
        }
        void Recycle()
        {
            flying = false;
            world.RecycleBullet(this);
        }
        public void Despawn()
        {
            if (flying)
                Recycle();
        }
    }
}
