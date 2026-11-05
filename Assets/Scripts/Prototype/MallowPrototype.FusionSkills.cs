using System.Collections.Generic;
using UnityEngine;

namespace MallowSpellpack
{
    public sealed partial class MallowPrototype
    {
        private SkillDataDto flameRules, electricRules;
        private float nextFlame, nextElectric, pausedFlame, pausedElectric;
        private SkillId projectileSkill = SkillId.WaterBolt;
        public SkillId TargetedProjectile => projectileSkill;
        public bool FlameWallAutomatic { get; private set; }
        public bool ElectricOrbAutomatic { get; private set; }
        public float FlameRemaining => CardSelectionOpen ? pausedFlame : Mathf.Max(0, nextFlame - Time.time);
        public float ElectricRemaining => CardSelectionOpen ? pausedElectric : Mathf.Max(0, nextElectric - Time.time);

        public bool CastFlameWall(bool automatic = false)
        {
            if (CombatPaused || (!automatic && InventoryOpen) || !Skills.IsActive(SkillId.FlameWall) || FlameRemaining > 0)
                return false;
            CancelTargeting();
            nextFlame = Time.time + SkillCooldown(flameRules.Cooldown);
            float size = SkillSize(SkillId.FlameWall);
            StartCoroutine(WindWallEffect(flameRules.Size * size, flameRules.Range * size, flameRules.Duration * (1 + Player.Stats.DurationPercent / 100f),
                flameRules.HitInterval, Player.Snapshot(DamageType.Magical), SkillPower(SkillId.FlameWall) * Player.DamageMultiplier, Player.Bonus, Element.Fire));
            Notify("화염 장벽 · 회전하는 불꽃");
            return true;
        }

        private bool FireElectricOrb(Vector2 point)
        {
            if (CombatPaused || !Skills.IsActive(SkillId.ElectricOrb) || ElectricRemaining > 0)
                return false;
            Vector2 direction = point - (Vector2)Player.transform.position;
            if (direction.sqrMagnitude < .04f)
                return false;
            direction.Normalize();
            int count = Skills.ProjectileCount(SkillId.ElectricOrb);
            bool fired = false;
            float size = SkillSize(SkillId.ElectricOrb);
            for (int i = 0; i < count; i++)
            {
                float angle = count == 1 ? 0 : electricRules.FanAngle * (i / (float)(count - 1) - .5f);
                Vector2 heading = Quaternion.Euler(0, 0, angle) * direction;
                fired |= FireBolt(heading, Element.Lightning, SkillPower(SkillId.ElectricOrb), int.MaxValue, Skills.ProjectileSpeed(SkillId.ElectricOrb),
                    size, electricRules.Range, electricRules.ChainRange * size) != null;
            }
            if (fired)
                nextElectric = Time.time + SkillCooldown(electricRules.Cooldown);
            return fired;
        }

        public void ShowElectricDischarge(Vector2 from, Vector2 target, float size)
        {
            StartCoroutine(LightningEffect(new List<Vector2>(2) { from, target }, size));
        }

        private void TickFusionSkills()
        {
            if (CombatPaused)
                return;
            if (FlameWallAutomatic && Skills.IsActive(SkillId.FlameWall) && FlameRemaining <= 0)
            {
                float size = SkillSize(SkillId.FlameWall);
                foreach (SlimeEnemy enemy in enemies)
                    if (enemy != null && enemy.Alive && Mathf.Abs(Vector2.Distance(Player.transform.position,
                        enemy.transform.position) - flameRules.Size * size) <= flameRules.Range * size * .5f + enemy.Radius)
                    {
                        CastFlameWall(true);
                        break;
                    }
            }
            if (ElectricOrbAutomatic && Skills.IsActive(SkillId.ElectricOrb) && ElectricRemaining <= 0
                && !(BoltTargeting && projectileSkill == SkillId.ElectricOrb))
            {
                SlimeEnemy target = NearestInRange(Player.transform.position, electricRules.Range);
                if (target != null)
                    FireElectricOrb(target.transform.position);
            }
        }

        public bool EnhanceProjectileCount()
        {
            if (CombatPaused || !Skills.Enhance(SkillId.ElectricOrb, SkillUpgradeType.ProjectileCount, Gold, out int cost))
                return false;
            Gold -= cost;
            Skills.Publish();
            MarkProgressChanged(true);
            Notify($"전기 물방울 · 투사체 {Skills.ProjectileCount(SkillId.ElectricOrb)}발");
            return true;
        }
        public bool EnhanceElectricSpeed()
        {
            if (CombatPaused || !Skills.Enhance(SkillId.ElectricOrb, SkillUpgradeType.Speed, Gold, out int cost))
                return false;
            Gold -= cost;
            Skills.Publish();
            MarkProgressChanged(true);
            Notify($"전기 물방울 · 속도 {Skills.ProjectileSpeed(SkillId.ElectricOrb):0.#}");
            return true;
        }
    }
}
