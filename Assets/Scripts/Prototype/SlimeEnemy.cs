using UnityEngine;

namespace MallowSpellpack
{
    public sealed class SlimeEnemy : MonoBehaviour
    {
        public Element Element { get; private set; }
        public ElementValues Resistance;
        public float Speed = 1.1f;
        public int ContactDamage = 9;
        public float Radius => .38f;
        public int Health { get; private set; }
        public bool Alive => Health > 0;
        public int MaxHealth { get; private set; }
        SpriteRenderer body;
        Transform healthFill;
        Color color;
        float flash;
        float phase;

        public void Initialize(MallowPrototype world, Element element, int health, float speed)
        {
            Element = element; Health = MaxHealth = health; Speed = speed;
            color = PrototypeVisuals.ElementColor(element);
            phase = Random.value * 6.28f;
            world.Visuals.Shape("Shadow", transform, new Vector3(0, -.27f, 0), new Vector2(.85f, .25f), new Color(0, 0, 0, .18f), 2);
            body = world.Visuals.Shape("Slime", transform, Vector3.zero, new Vector2(.78f, .65f), color, 10);
            for (int i = -1; i <= 1; i += 2)
                world.Visuals.Shape("Eye", transform, new Vector3(.14f * i, .05f, 0), new Vector2(.075f, .12f), new Color(.1f, .15f, .23f), 11);
            world.Visuals.Shape("HealthTrack", transform, new Vector3(0, .48f, 0), new Vector2(.7f, .06f), new Color(.12f, .2f, .22f), 12, false);
            healthFill = world.Visuals.Shape("Health", transform, new Vector3(0, .48f, 0), new Vector2(.7f, .06f), new Color(.35f, .9f, .6f), 13, false).transform;
        }
        public void Tick(Vector2 player, float delta)
        {
            if (!Alive) return;
            transform.position = Vector2.MoveTowards(transform.position, player, Speed * delta);
            flash = Mathf.Max(0, flash - delta);
            body.color = flash > 0 ? Color.white : color;
            float bounce = Mathf.Sin(Time.time * 7 + phase) * .07f;
            body.transform.localScale = new Vector3(.78f + bounce, .65f - bounce, 1);
        }
        public void TakeDamage(int damage, MallowPrototype world)
        {
            if (!Alive || damage <= 0) return;
            Health = Mathf.Max(0, Health - damage); flash = .12f;
            healthFill.localScale = new Vector3(.7f * Health / MaxHealth, .06f, 1);
            world.FlashAt(transform.position, .22f, Color.white, .13f);
            if (Health == 0)
            {
                world.RecordKill();
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }
    }
}
