using UnityEngine;

/// <summary>
/// Partículas simples feitas com sprites: brilhos (coleta, pulo duplo) e poeira (aterrissagem).
/// Cada partícula se move, gira, encolhe, desbota e se destrói sozinha.
/// </summary>
public class SparkleFX : MonoBehaviour
{
    static Sprite sparkleSprite, dustSprite;

    Vector3 velocity;
    float life, maxLife, gravity, spin;
    SpriteRenderer sr;

    public static void Burst(Vector3 position, Color color, int count = 8)
    {
        Load();
        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
            var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            Spawn(sparkleSprite, position, color, dir * Random.Range(2f, 4f), 0.5f, 2f, 540f);
        }
    }

    public static void Dust(Vector3 position, int count = 5)
    {
        Load();
        for (int i = 0; i < count; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            var v = new Vector3(side * Random.Range(1f, 2.5f), Random.Range(0.2f, 0.8f), 0f);
            Spawn(dustSprite, position, new Color(1f, 0.95f, 1f, 0.85f), v, 0.35f, 0f, 0f);
        }
    }

    static void Load()
    {
        if (sparkleSprite == null) sparkleSprite = Resources.Load<Sprite>("FX/sparkle");
        if (dustSprite == null) dustSprite = Resources.Load<Sprite>("FX/dust");
    }

    static void Spawn(Sprite sprite, Vector3 pos, Color color, Vector3 velocity, float life, float gravity, float spin)
    {
        var go = new GameObject("FX");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 30;
        var fx = go.AddComponent<SparkleFX>();
        fx.sr = sr;
        fx.velocity = velocity;
        fx.life = fx.maxLife = life;
        fx.gravity = gravity;
        fx.spin = spin;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) { Destroy(gameObject); return; }
        transform.position += velocity * Time.deltaTime;
        velocity.y -= gravity * Time.deltaTime;
        velocity *= 1f - 2.5f * Time.deltaTime;
        transform.Rotate(0f, 0f, spin * Time.deltaTime);
        float k = life / maxLife;
        var c = sr.color; c.a = k; sr.color = c;
        transform.localScale = Vector3.one * (0.4f + 0.6f * k);
    }
}
