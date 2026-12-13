using UnityEngine;

namespace SugarRushGirl
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] Vector3 offset = new Vector3(5f, 0f, 0f);
        [SerializeField] float speed = 2f;
        [SerializeField] float waitTime = 0.6f;

        const float ArrivalThreshold = 0.0001f;

        public Vector3 Offset => offset;
        public Vector2 Velocity { get; private set; }

        Rigidbody2D rb;
        Vector2 pointA, pointB;
        bool movingToB = true;
        float waitTimer;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            pointA = transform.position;
            pointB = pointA + (Vector2)offset;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (waitTimer > 0f)
            {
                waitTimer -= dt;
                Velocity = Vector2.zero;
                return;
            }

            Vector2 target = movingToB ? pointB : pointA;
            Vector2 next = Vector2.MoveTowards(rb.position, target, speed * dt);
            Velocity = (next - rb.position) / dt;
            rb.MovePosition(next);

            if ((next - target).sqrMagnitude < ArrivalThreshold)
            {
                movingToB = !movingToB;
                waitTimer = waitTime;
            }
        }

        void OnDrawGizmos()
        {
            Vector3 start = Application.isPlaying ? (Vector3)pointA : transform.position;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(start, start + offset);
            Gizmos.DrawWireCube(start + offset, new Vector3(3f, 0.5f, 0f));
        }
    }
}
