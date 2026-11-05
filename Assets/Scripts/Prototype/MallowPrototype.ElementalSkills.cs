using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    public sealed partial class MallowPrototype
    {
        private SkillDataDto windRules;
        private SkillDataDto lightningRules;
        private float nextWind, nextLightning, pausedWind, pausedLightning;
        private readonly List<Transform> elementalEffects = new List<Transform>();

        public bool WindAutomatic { get; private set; }
        public bool LightningAutomatic { get; private set; }
        public float WindRemaining => CardSelectionOpen ? pausedWind : Mathf.Max(0, nextWind - Time.time);
        public float LightningRemaining => CardSelectionOpen ? pausedLightning : Mathf.Max(0, nextLightning - Time.time);

        public float SkillRemaining(SkillId id)
        {
            switch (id)
            {
                case SkillId.WaterBolt: return BoltRemaining;
                case SkillId.FireArea: return AreaRemaining;
                case SkillId.Earthquake: return EarthRemaining;
                case SkillId.WindWall: return WindRemaining;
                case SkillId.ChainLightning: return LightningRemaining;
                case SkillId.FlameWall: return FlameRemaining;
                case SkillId.ElectricOrb: return ElectricRemaining;
                default: return 0;
            }
        }

        public bool SkillAutomatic(SkillId id)
        {
            switch (id)
            {
                case SkillId.WaterBolt: return BoltAutomatic;
                case SkillId.FireArea: return AreaAutomatic;
                case SkillId.Earthquake: return EarthAutomatic;
                case SkillId.WindWall: return WindAutomatic;
                case SkillId.ChainLightning: return LightningAutomatic;
                case SkillId.FlameWall: return FlameWallAutomatic;
                case SkillId.ElectricOrb: return ElectricOrbAutomatic;
                default: return false;
            }
        }

        public void UseSkill(SkillId id)
        {
            if (!Skills.IsActive(id))
                return;
            switch (id)
            {
                case SkillId.WaterBolt: BeginBoltTargeting(); break;
                case SkillId.FireArea: BeginAreaTargeting(); break;
                case SkillId.Earthquake: CastEarthquake(); break;
                case SkillId.WindWall: CastWindWall(); break;
                case SkillId.ChainLightning: CastChainLightning(); break;
                case SkillId.FlameWall: CastFlameWall(); break;
                case SkillId.ElectricOrb: BeginProjectileTargeting(id); break;
            }
        }

        public void ToggleSkillAutomatic(SkillId id)
        {
            if (CombatPaused || InventoryOpen || !Skills.IsActive(id))
                return;
            switch (id)
            {
                case SkillId.WaterBolt: ToggleAutomaticSkill(true); break;
                case SkillId.FireArea: ToggleAutomaticSkill(false); break;
                case SkillId.Earthquake: ToggleEarthAutomatic(); break;
                case SkillId.WindWall:
                    WindAutomatic = !WindAutomatic;
                    Notify("바람 벽 · 자동 사용 " + (WindAutomatic ? "켜짐" : "꺼짐"));
                    break;
                case SkillId.ChainLightning:
                    LightningAutomatic = !LightningAutomatic;
                    Notify("연쇄 번개 · 자동 사용 " + (LightningAutomatic ? "켜짐" : "꺼짐"));
                    break;
                case SkillId.FlameWall:
                    FlameWallAutomatic = !FlameWallAutomatic;
                    Notify("화염 장벽 · AUTO " + (FlameWallAutomatic ? "켜짐" : "꺼짐"));
                    break;
                case SkillId.ElectricOrb:
                    ElectricOrbAutomatic = !ElectricOrbAutomatic;
                    Notify("전기 물방울 · AUTO " + (ElectricOrbAutomatic ? "켜짐" : "꺼짐"));
                    break;
                default: return;
            }
            MarkProgressChanged();
        }

        public bool CastWindWall(bool automatic = false)
        {
            if (CombatPaused || (!automatic && InventoryOpen) || windRules == null
                || !Skills.IsActive(SkillId.WindWall) || WindRemaining > 0)
                return false;

            CancelTargeting();
            nextWind = Time.time + SkillCooldown(windRules.Cooldown);
            float size = SkillSize(SkillId.WindWall);
            StartCoroutine(WindWallEffect(windRules.Size * size, windRules.Range * size,
                windRules.Duration * (1 + Player.Stats.DurationPercent / 100f), windRules.HitInterval, Player.Snapshot(DamageType.Magical), SkillPower(SkillId.WindWall) * Player.DamageMultiplier, Player.Bonus));
            Notify("바람 벽 · 주변을 회전하며 공격");
            return true;
        }

        private bool WindHasTarget()
        {
            float size = SkillSize(SkillId.WindWall);
            float radius = windRules.Size * size, halfThickness = windRules.Range * size * .5f;
            foreach (SlimeEnemy enemy in enemies)
                if (enemy != null && enemy.Alive
                    && Mathf.Abs(Vector2.Distance(Player.transform.position, enemy.transform.position) - radius)
                    <= halfThickness + enemy.Radius)
                    return true;
            return false;
        }

        public bool CastChainLightning(bool automatic = false)
        {
            if (CombatPaused || (!automatic && InventoryOpen) || lightningRules == null
                || !Skills.IsActive(SkillId.ChainLightning) || LightningRemaining > 0)
                return false;

            SlimeEnemy target = NearestInRange(Player.transform.position, lightningRules.Range);
            if (target == null)
            {
                if (!automatic)
                    Notify("연쇄 번개 · 사거리 안에 적이 없습니다");
                return false;
            }

            CancelTargeting();
            nextLightning = Time.time + SkillCooldown(lightningRules.Cooldown);
            var hit = new HashSet<ulong>();
            var points = new List<Vector2> { Player.transform.position };
            AttackSnapshot attack = Player.Snapshot(DamageType.Magical);
            float size = SkillSize(SkillId.ChainLightning);
            float power = SkillPower(SkillId.ChainLightning) * Player.DamageMultiplier;
            ElementValues bonus = Player.Bonus;
            for (int i = 0; i < lightningRules.ChainTargets && target != null && !CombatPaused; i++)
            {
                Vector2 point = target.transform.position;
                hit.Add(target.SpawnId);
                points.Add(point);
                target.TakeDamage(CombatRules.Damage(attack, power, Element.Lightning, bonus, target.Resistance), this);
                target = NearestInRange(point, lightningRules.ChainRange * size, hit);
            }
            StartCoroutine(LightningEffect(points, size));
            Notify($"연쇄 번개 · {hit.Count}마리 타격");
            return true;
        }

        private SlimeEnemy NearestInRange(Vector2 origin, float range, HashSet<ulong> excluded = null)
        {
            SlimeEnemy nearest = null;
            float shortest = range * range;
            foreach (SlimeEnemy enemy in enemies)
            {
                if (enemy == null || !enemy.Alive || (excluded != null && excluded.Contains(enemy.SpawnId)))
                    continue;
                float distance = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
                if (distance <= shortest)
                {
                    shortest = distance;
                    nearest = enemy;
                }
            }
            return nearest;
        }

        private Transform CreateElementalEffect(string name, Vector2 position)
        {
            var root = new GameObject(name).transform;
            root.SetParent(runtimeRoot, false);
            root.position = position;
            elementalEffects.Add(root);
            return root;
        }

        private void ReleaseElementalEffect(Transform root)
        {
            elementalEffects.Remove(root);
            if (root != null)
                Destroy(root.gameObject);
        }

        private void ClearElementalEffects()
        {
            foreach (Transform root in elementalEffects)
            {
                if (root == null)
                    continue;
                root.gameObject.SetActive(false);
                Destroy(root.gameObject);
            }
            elementalEffects.Clear();
        }

        private void ClearConsumedSkillEffects(SkillId result)
        {
            if (result != SkillId.FlameWall)
                return;
            for (int i = elementalEffects.Count - 1; i >= 0; i--)
            {
                Transform root = elementalEffects[i];
                if (root == null || root.name != "WindWall")
                    continue;
                root.gameObject.SetActive(false);
                Destroy(root.gameObject);
                elementalEffects.RemoveAt(i);
            }
        }

        private IEnumerator WindWallEffect(float radius, float thickness, float duration, float interval,
            AttackSnapshot attack, float power, ElementValues bonus, Element element = Element.Wind)
        {
            Transform root = CreateElementalEffect(element == Element.Fire ? "FlameWall" : "WindWall", Player.transform.position);
            const int arcCount = 6, pointCount = 18;
            var shadows = new LineRenderer[arcCount];
            var streaks = new LineRenderer[arcCount];
            var positions = new Vector3[pointCount];
            bool fire = element == Element.Fire;
            var flames = fire ? new SpriteRenderer[12] : null;
            if (fire)
                for (int i = 0; i < flames.Length; i++)
                    flames[i] = Visuals.SkillFlame("WallFlame", root, Vector2.zero,
                        new Vector2(thickness, thickness * 1.8f), new Color(1, .45f, .03f), 10);
            for (int i = 0; i < arcCount; i++)
            {
                shadows[i] = Visuals.SkillStroke("WindEdge", root, thickness * .42f, new Color(.08f, .48f, .42f), 7);
                streaks[i] = Visuals.SkillStroke("WindStreak", root, thickness * .22f, new Color(.7f, 1f, .88f), 8);
            }

            float elapsed = 0, nextHit = 0;
            while (elapsed < duration && root != null)
            {
                if (CombatPaused)
                {
                    yield return null;
                    continue;
                }

                root.position = Player.transform.position;
                if (elapsed >= nextHit)
                {
                    nextHit += interval;
                    Vector2 center = Player.transform.position;
                    foreach (SlimeEnemy enemy in enemies)
                    {
                        if (CombatPaused)
                            break;
                        if (enemy == null || !enemy.Alive)
                            continue;
                        float distance = Vector2.Distance(center, enemy.transform.position);
                        if (Mathf.Abs(distance - radius) <= thickness * .5f + enemy.Radius)
                            enemy.TakeDamage(CombatRules.Damage(attack, power, element, bonus, enemy.Resistance), this);
                    }
                }

                float alpha = Mathf.Min(1, (duration - elapsed) / .3f);
                if (fire)
                    for (int i = 0; i < flames.Length; i++)
                    {
                        float angle = (i * 30 + elapsed * 180) * Mathf.Deg2Rad;
                        flames[i].transform.localPosition = new Vector3(Mathf.Cos(angle) * radius,
                            Mathf.Sin(angle) * radius + thickness * .35f, 0);
                        flames[i].transform.localScale = new Vector3(thickness * .9f,
                            thickness * (1.5f + Mathf.Sin(elapsed * 20 + i) * .4f), 1);
                        flames[i].color = new Color(1, .55f + Mathf.Sin(elapsed * 13 + i) * .2f, .04f, alpha);
                    }
                for (int arc = 0; arc < arcCount; arc++)
                {
                    for (int p = 0; p < pointCount; p++)
                    {
                        float angle = (arc * 60 + p * 52f / (pointCount - 1) + elapsed * 210) * Mathf.Deg2Rad;
                        float distance = radius + Mathf.Sin(angle * 3 + elapsed * 8) * thickness * .14f;
                        positions[p] = new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, 0);
                    }
                    shadows[arc].positionCount = streaks[arc].positionCount = pointCount;
                    shadows[arc].SetPositions(positions);
                    streaks[arc].SetPositions(positions);
                    shadows[arc].startColor = shadows[arc].endColor = fire ? new Color(.8f, .14f, .02f, alpha)
                        : new Color(.08f, .48f, .42f, alpha * .7f);
                    streaks[arc].startColor = fire ? new Color(1, .95f, .5f, alpha) : new Color(.9f, 1f, .95f, alpha);
                    streaks[arc].endColor = fire ? new Color(1, .45f, .03f, alpha * .5f) : new Color(.3f, .9f, .72f, alpha * .35f);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
            ReleaseElementalEffect(root);
        }

        private IEnumerator LightningEffect(List<Vector2> points, float size)
        {
            Transform root = CreateElementalEffect("ChainLightning", Vector2.zero);
            var lines = new List<LineRenderer>();
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 from = points[i - 1], to = points[i];
                Vector2 offset = to - from;
                Vector2 sideways = new Vector2(-offset.y, offset.x).normalized;
                var positions = new Vector3[9];
                for (int p = 0; p < positions.Length; p++)
                {
                    float t = p / (float)(positions.Length - 1);
                    float jitter = p == 0 || p == positions.Length - 1 ? 0 : (p % 2 == 0 ? 1 : -1) * .14f * size;
                    positions[p] = Vector2.Lerp(from, to, t) + sideways * jitter;
                }
                LineRenderer glow = Visuals.SkillStroke("LightningGlow", root, .16f * size, new Color(.87f, .48f, .05f), 24);
                LineRenderer core = Visuals.SkillStroke("LightningCore", root, .055f * size, new Color(1f, 1f, .76f), 25);
                glow.positionCount = core.positionCount = positions.Length;
                glow.SetPositions(positions);
                core.SetPositions(positions);
                lines.Add(glow);
                lines.Add(core);
                Visuals.SkillShape("LightningImpact", root, to, Vector2.one * .3f * size, new Color(1, .92f, .35f), 26);
            }
            float elapsed = 0;
            const float duration = .24f;
            while (elapsed < duration && root != null)
            {
                if (!CombatPaused)
                {
                    elapsed += Time.deltaTime;
                    float alpha = 1 - elapsed / duration;
                    foreach (LineRenderer line in lines)
                    {
                        Color color = line.startColor;
                        color.a = Mathf.Max(0, alpha);
                        line.startColor = line.endColor = color;
                    }
                }
                yield return null;
            }
            ReleaseElementalEffect(root);
        }

        private IEnumerator FireAreaEffect(Vector2 center, float radius)
        {
            Transform root = CreateElementalEffect("FireAreaFlames", center);
            SpriteRenderer scorch = Visuals.SkillShape("ScorchedGround", root, Vector2.zero,
                Vector2.one * radius * 2, new Color(.32f, .12f, .05f, .55f), -6);
            SpriteRenderer heat = Visuals.SkillShape("FireGlow", root, Vector2.zero,
                Vector2.one * radius * 1.9f, new Color(1, .35f, .03f, .35f), -5);
            const int flameCount = 18;
            var flames = new SpriteRenderer[flameCount];
            var cores = new SpriteRenderer[flameCount];
            var positions = new Vector3[flameCount];
            var embers = new SpriteRenderer[8];
            for (int i = 0; i < embers.Length; i++)
                embers[i] = Visuals.SkillShape("Ember", root, Vector2.zero,
                    Vector2.one * radius * .055f, new Color(1, .75f, .12f), 12);
            for (int i = 0; i < flameCount; i++)
            {
                float angle = i * 137.5f * Mathf.Deg2Rad;
                float distance = radius * Mathf.Sqrt((i + .5f) / flameCount) * .78f;
                positions[i] = new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, 0);
                flames[i] = Visuals.SkillFlame("Flame", root, positions[i], Vector2.one, new Color(1, .22f, .02f), 9);
                cores[i] = Visuals.SkillFlame("FlameCore", root, positions[i], Vector2.one, new Color(1, .88f, .28f), 10);
            }

            float elapsed = 0;
            const float duration = .9f;
            while (elapsed < duration && root != null)
            {
                if (CombatPaused)
                {
                    yield return null;
                    continue;
                }
                elapsed += Time.deltaTime;
                float alpha = Mathf.Clamp01((duration - elapsed) / .35f);
                scorch.color = new Color(.32f, .12f, .05f, .55f * alpha);
                heat.color = new Color(1, .35f, .03f, (.26f + Mathf.Sin(elapsed * 20) * .06f) * alpha);
                for (int i = 0; i < flameCount; i++)
                {
                    float flicker = .8f + Mathf.Sin(elapsed * 19 + i * 2.4f) * .2f;
                    float height = radius * .62f * flicker;
                    Vector3 position = positions[i] + Vector3.up * (height * .28f);
                    flames[i].transform.localPosition = position;
                    flames[i].transform.localScale = new Vector3(radius * .3f, height, 1);
                    flames[i].transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 12 + i) * 10);
                    flames[i].color = new Color(1, .22f + flicker * .1f, .02f, alpha * .9f);
                    cores[i].transform.localPosition = position - Vector3.up * height * .08f;
                    cores[i].transform.localScale = new Vector3(radius * .14f, height * .6f, 1);
                    cores[i].color = new Color(1, .9f, .3f, alpha);
                }
                for (int i = 0; i < embers.Length; i++)
                {
                    float t = Mathf.Repeat(elapsed * 1.4f + i / (float)embers.Length, 1);
                    float angle = i * 137.5f * Mathf.Deg2Rad;
                    embers[i].transform.localPosition = new Vector3(Mathf.Cos(angle) * radius * .7f,
                        Mathf.Sin(angle) * radius * .55f + t * radius * .7f, 0);
                    embers[i].color = new Color(1, .75f, .12f, (1 - t) * alpha);
                }
                yield return null;
            }
            ReleaseElementalEffect(root);
        }
    }
}
