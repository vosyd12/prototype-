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
            if (state == EnemyActionState.Windup)
                squash = .4f * Mathf.SmoothStep(0, 1, phase);

            else if (state == EnemyActionState.Airborne)
                squash = phase < .12f ? Mathf.Lerp(.4f, -.22f, Mathf.SmoothStep(0, 1, phase / .12f))
                    : -.22f * Mathf.Cos(Mathf.Clamp01((phase - .12f) / .88f) * Mathf.PI * .5f);

            else
                squash = phase < .18f ? .32f * Mathf.Sin(phase / .18f * Mathf.PI * .5f)
                    : .32f * Mathf.Cos((phase - .18f) / .82f * Mathf.PI * 3) * Mathf.Pow(1 - (phase - .18f) / .82f, 2);

        }
    }
}
