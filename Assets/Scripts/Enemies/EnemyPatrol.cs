using UnityEngine;

namespace SugarRushGirl
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(Collider2D))]
    public class EnemyPatrol : MonoBehaviour
    {
        static readonly int DieHash = Animator.StringToHash("Die");

        [SerializeField] float speed = 1.6f;
        [SerializeField] int direction = -1;
        [SerializeField] LayerMask groundLayers;

        const float FlipCooldown = 0.25f;
        const float DestroyDelay = 0.6f;

        public bool IsDead { get; private set; }

        Rigidbody2D rb;
        Animator anim;
        SpriteRenderer sr;
        Collider2D col;
        float flipTimer;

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
            flipTimer -= Time.fixedDeltaTime;

            if (flipTimer <= 0f && IsGrounded() && (!HasGroundAhead() || HasWallAhead()))
            {
                direction = -direction;
                flipTimer = FlipCooldown;
            }

            rb.linearVelocity = new Vector2(direction * speed, rb.linearVelocity.y);
            sr.flipX = direction > 0;
        }

        bool IsGrounded() => Physics2D.Raycast(rb.position, Vector2.down, 0.6f, groundLayers);

        bool HasGroundAhead() =>
            Physics2D.Raycast(rb.position + new Vector2(direction * 0.4f, 0f), Vector2.down, 0.8f, groundLayers);

        bool HasWallAhead() =>
            Physics2D.Raycast(rb.position + new Vector2(0f, -0.15f), Vector2.right * direction, 0.45f, groundLayers);

        public void Stomp()
        {
            if (IsDead) return;
            IsDead = true;
            anim.SetTrigger(DieHash);
            AudioManager.Instance.Play(Sfx.Stomp);
            col.enabled = false;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
            SparkleFX.Burst(transform.position, new Color(1f, 0.65f, 0.85f), 8);
            Destroy(gameObject, DestroyDelay);
        }
    }
}
