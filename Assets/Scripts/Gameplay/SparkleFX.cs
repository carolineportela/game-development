using UnityEngine;

namespace SugarRushGirl
{
    public class SparkleFX : MonoBehaviour
    {
        const string SparklePath = "FX/sparkle";
        const string DustPath = "FX/dust";
        const int SortingOrder = 30;

        static Sprite sparkleSprite;
        static Sprite dustSprite;

        SpriteRenderer sr;
        Vector3 velocity;
        float life, maxLife, gravity, spin;

        public static void Burst(Vector3 position, Color color, int count = 8)
        {
            LoadSprites();
            for (int i = 0; i < count; i++)
            {
                float angle = i / (float)count * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Spawn(sparkleSprite, position, color, direction * Random.Range(2f, 4f), 0.5f, 2f, 540f);
            }
        }

        public static void Dust(Vector3 position, int count = 5)
        {
            LoadSprites();
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                var v = new Vector3(side * Random.Range(1f, 2.5f), Random.Range(0.2f, 0.8f), 0f);
                Spawn(dustSprite, position, new Color(1f, 0.95f, 1f, 0.85f), v, 0.35f, 0f, 0f);
            }
        }

        static void LoadSprites()
        {
            if (sparkleSprite == null) sparkleSprite = Resources.Load<Sprite>(SparklePath);
            if (dustSprite == null) dustSprite = Resources.Load<Sprite>(DustPath);
        }

        static void Spawn(Sprite sprite, Vector3 position, Color color, Vector3 velocity, float life, float gravity, float spin)
        {
            var go = new GameObject(nameof(SparkleFX));
            go.transform.position = position;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = SortingOrder;

            var fx = go.AddComponent<SparkleFX>();
            fx.sr = renderer;
            fx.velocity = velocity;
            fx.life = fx.maxLife = life;
            fx.gravity = gravity;
            fx.spin = spin;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += velocity * Time.deltaTime;
            velocity.y -= gravity * Time.deltaTime;
            velocity *= 1f - 2.5f * Time.deltaTime;
            transform.Rotate(0f, 0f, spin * Time.deltaTime);

            float t = life / maxLife;
            Color c = sr.color;
            c.a = t;
            sr.color = c;
            transform.localScale = Vector3.one * (0.4f + 0.6f * t);
        }
    }
}
