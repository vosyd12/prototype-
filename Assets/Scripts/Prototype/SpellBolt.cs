using UnityEngine;

namespace MallowSpellpack
{
    public sealed class SpellBolt : MonoBehaviour
    {
        MallowPrototype world;
        Vector2 direction;
        float speed, life = 1.6f;
        int damageAttack, pierces;
        float power;
        Element element;
        ElementValues bonus;
        readonly System.Collections.Generic.HashSet<SlimeEnemy> hit = new System.Collections.Generic.HashSet<SlimeEnemy>();
        public void Initialize(MallowPrototype owner, Vector2 heading, Element attribute, float multiplier, int penetration, float velocity)
        {
            world = owner; direction = heading.normalized; element = attribute;
            power = multiplier; pierces = penetration; speed = velocity;
            damageAttack = world.Player.Attack; bonus = world.Player.Bonus;
            world.Visuals.Shape("Glow", transform, Vector3.zero, new Vector2(.33f, .33f), PrototypeVisuals.ElementColor(element), 30);
            world.Visuals.Shape("Core", transform, Vector3.zero, new Vector2(.13f, .13f), Color.white, 31);
        }
        void Update()
        {
            if (world == null) { Destroy(gameObject); return; }
            float delta = Time.deltaTime;
            Vector2 from = transform.position;
            Vector2 to = from + direction * (speed * delta);
            transform.position = to;
            // 선분 판정으로 빠른 투사체의 프레임 사이 관통 누락을 방지한다.
            foreach (SlimeEnemy enemy in world.Enemies)
            {
                if (enemy == null || !enemy.Alive || hit.Contains(enemy)) continue;
                Vector2 segment = to - from;
                float t = segment.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot((Vector2)enemy.transform.position - from, segment) / segment.sqrMagnitude) : 0;
                if (Vector2.Distance(enemy.transform.position, from + segment * t) > enemy.Radius + .16f) continue;
                hit.Add(enemy);
                enemy.TakeDamage(CombatRules.Damage(damageAttack, power, element, bonus, enemy.Resistance), world);
                if (pierces-- <= 0) { Destroy(gameObject); return; }
            }
            life -= delta;
            if (life <= 0) Destroy(gameObject);
        }
    }
}
