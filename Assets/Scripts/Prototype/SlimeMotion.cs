using UnityEngine;

namespace MallowSpellpack
{
    public static class SlimeMotion
    {
        public static void SampleAttack(EnemyActionState state, float phase, float leapHeight,
            out float height, out float squash)
        {
            phase = Mathf.Clamp01(phase);
            float arc = Mathf.Sin(phase * Mathf.PI);
            height = state == EnemyActionState.Airborne ? arc * leapHeight : 0;
            squash = state == EnemyActionState.Windup ? .32f * phase
                : state == EnemyActionState.Airborne ? -.18f * arc : .3f * (1 - phase);
        }
    }
}
