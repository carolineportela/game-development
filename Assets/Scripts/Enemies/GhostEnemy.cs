using UnityEngine;

namespace SugarRushGirl
{
    [RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
    public class GhostEnemy : MonoBehaviour
    {
        [SerializeField] float patrolDistance = 2.5f;
        [SerializeField] float patrolSpeed = 1.2f;
        [SerializeField] float chaseRange = 5f;
        [SerializeField] float chaseSpeed = 1.8f;
        [SerializeField] float bobAmplitude = 0.3f;

        const float LeashMultiplier = 1.6f;
        const float BooCooldown = 5f;

        Rigidbody2D rb;
        SpriteRenderer sr;
        Vector2 home;
        float elapsed, booTimer;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            sr = GetComponent<SpriteRenderer>();
            home = transform.position;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            elapsed += dt;
            booTimer -= dt;

            Vector2 position = rb.position;
            Vector2 next = TryGetChaseTarget(position, out Vector2 target)
                ? Vector2.MoveTowards(position, target, chaseSpeed * dt)
                : Vector2.MoveTowards(position, PatrolTarget(), patrolSpeed * 2f * dt);

            if (Mathf.Abs(next.x - position.x) > 0.001f) sr.flipX = next.x > position.x;
            rb.MovePosition(next);
        }

        bool TryGetChaseTarget(Vector2 position, out Vector2 target)
        {
            target = default;
            var player = PlayerController.Instance;
            if (player == null) return false;

            target = player.transform.position;
            bool inRange = Vector2.Distance(target, position) < chaseRange;
            bool nearHome = Vector2.Distance(target, home) < chaseRange * LeashMultiplier;
            if (!inRange || !nearHome) return false;

            if (booTimer <= 0f)
            {
                AudioManager.Instance.Play(Sfx.Ghost);
                booTimer = BooCooldown;
            }
            return true;
        }

        Vector2 PatrolTarget()
        {
            float x = Mathf.Sin(elapsed * patrolSpeed / patrolDistance * 2f) * patrolDistance;
            float y = Mathf.Sin(elapsed * 2.2f) * bobAmplitude;
            return home + new Vector2(x, y);
        }
    }
}
