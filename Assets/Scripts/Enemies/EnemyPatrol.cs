using UnityEngine;

/// <summary>
/// Cupcake malvado: anda de um lado para o outro e vira ao encontrar parede ou beirada
/// (detectadas com Raycast2D). Pode ser derrotado pulando em cima.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyPatrol : MonoBehaviour
{
    public float speed = 1.6f;
    public int direction = -1;
    public LayerMask groundLayers;

    public bool IsDead { get; private set; }

    Rigidbody2D rb;
    Animator anim;
    SpriteRenderer sr;
    Collider2D col;
    float flipCooldown;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
    }

    void FixedUpdate()
    {
        if (IsDead) return;
        flipCooldown -= Time.fixedDeltaTime;
        Vector2 pos = rb.position;

        bool onGround = Physics2D.Raycast(pos, Vector2.down, 0.6f, groundLayers);
        if (onGround && flipCooldown <= 0f)
        {
            bool groundAhead = Physics2D.Raycast(pos + new Vector2(direction * 0.4f, 0f), Vector2.down, 0.8f, groundLayers);
            bool wallAhead = Physics2D.Raycast(pos + new Vector2(0f, -0.15f), Vector2.right * direction, 0.45f, groundLayers);
            if (!groundAhead || wallAhead)
            {
                direction = -direction;
                flipCooldown = 0.25f;
            }
        }

        rb.linearVelocity = new Vector2(direction * speed, rb.linearVelocity.y);
        sr.flipX = direction > 0;
    }

    /// <summary>A Lila pulou em cima: o cupcake é amassado.</summary>
    public void Stomp()
    {
        if (IsDead) return;
        IsDead = true;
        anim.SetTrigger("Die");
        AudioManager.Instance.Play("stomp");
        col.enabled = false;
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.linearVelocity = Vector2.zero;
        SparkleFX.Burst(transform.position, new Color(1f, 0.65f, 0.85f), 8);
        Destroy(gameObject, 0.6f);
    }
}
