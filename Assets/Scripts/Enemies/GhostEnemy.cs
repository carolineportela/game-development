using UnityEngine;

/// <summary>
/// Fantasminha de algodão-doce: flutua patrulhando e persegue a Lila devagar quando
/// ela chega perto. Atravessa paredes e NÃO pode ser pisado: é preciso desviar.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class GhostEnemy : MonoBehaviour
{
    public float patrolDistance = 2.5f;
    public float patrolSpeed = 1.2f;
    public float chaseRange = 5f;
    public float chaseSpeed = 1.8f;
    public float bobAmplitude = 0.3f;

    Rigidbody2D rb;
    SpriteRenderer sr;
    Vector2 home;
    float t, booCooldown;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        home = transform.position;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        t += dt;
        booCooldown -= dt;
        Vector2 pos = rb.position;
        Vector2 next;

        var player = PlayerController.Instance;
        bool chase = player != null
                     && Vector2.Distance(player.transform.position, pos) < chaseRange
                     && Vector2.Distance(player.transform.position, home) < chaseRange * 1.6f;

        if (chase)
        {
            if (booCooldown <= 0f) { AudioManager.Instance.Play("ghost"); booCooldown = 5f; }
            next = Vector2.MoveTowards(pos, player.transform.position, chaseSpeed * dt);
        }
        else
        {
            Vector2 target = home + new Vector2(Mathf.Sin(t * patrolSpeed / patrolDistance * 2f) * patrolDistance,
                                                Mathf.Sin(t * 2.2f) * bobAmplitude);
            next = Vector2.MoveTowards(pos, target, patrolSpeed * 2f * dt);
        }

        if (Mathf.Abs(next.x - pos.x) > 0.001f) sr.flipX = next.x > pos.x;
        rb.MovePosition(next);
    }
}
