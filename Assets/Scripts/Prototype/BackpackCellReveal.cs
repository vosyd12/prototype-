using UnityEngine;
using UnityEngine.UI;

namespace MallowSpellpack
{
    [RequireComponent(typeof(Image))]
    public sealed class BackpackCellReveal : MonoBehaviour
    {
        private Image surface;
        private Image edge;
        private float elapsed;

        private void Awake()
        {
            surface = GetComponent<Image>();
            edge = PrototypeUi.AddSurfaceBorder(surface, new Color(.25f, .8f, .7f));
            Animate(0);
        }

        private void LateUpdate()
        {
            elapsed += Time.unscaledDeltaTime;
            Animate(Mathf.Clamp01(elapsed / .65f));
            if (elapsed >= .65f)
            {
                Destroy(edge.gameObject);
                Destroy(this);
            }
        }

        private void Animate(float progress)
        {
            Color tint = surface.color;
            tint.a = Mathf.Lerp(.25f, 1, Mathf.SmoothStep(0, 1, progress));
            surface.color = tint;
            edge.color = new Color(.25f, .8f, .7f, 1 - progress);
        }
    }
}
