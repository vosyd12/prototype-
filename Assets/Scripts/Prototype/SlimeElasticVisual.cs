using UnityEngine;

namespace MallowSpellpack
{
    // Presentation only: actor position, hit radius and target tracking never inherit deformation.
    public sealed class SlimeElasticVisual
    {
        private readonly Transform[] parts;
        private readonly Vector3[] positions, scales;
        private readonly Transform body;
        private readonly float bodyHeight;

        public SlimeElasticVisual(Transform visual)
        {
            parts = new Transform[visual.childCount];
            positions = new Vector3[parts.Length];
            scales = new Vector3[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i] = visual.GetChild(i);
                positions[i] = parts[i].localPosition;
                scales[i] = parts[i].localScale;
                if (parts[i].name == "Slime" || parts[i].name == "PetSlime")
                {
                    body = parts[i];
                    bodyHeight = scales[i].y;
                }
            }
        }

        public void Apply(float squash)
        {
            squash = Mathf.Clamp(squash, -.24f, .45f);
            float width = 1 + squash, height = 1 / width;
            float center = bodyHeight * (height - 1) * .5f;
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == null) continue;
                if (parts[i] == body)
                {
                    parts[i].localScale = new Vector3(scales[i].x * width, scales[i].y * height, scales[i].z);
                    parts[i].localPosition = positions[i] + Vector3.up * center;
                }
                else if (parts[i].name == "Eye")
                {
                    parts[i].localPosition = new Vector3(positions[i].x * width, positions[i].y * height + center, positions[i].z);
                    float expression = Mathf.Lerp(1, .22f, Mathf.Clamp01(squash / .4f));
                    parts[i].localScale = new Vector3(scales[i].x, scales[i].y * expression, scales[i].z);
                }
                else
                {
                    bool face = parts[i].name == "HungryMouth";
                    parts[i].localPosition = positions[i] + Vector3.up * (face ? center : center * 2);
                    // Crowns, bands and facial accessories keep their original shape.
                }
            }
        }
    }
}
