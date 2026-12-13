using UnityEngine;

/// <summary>
/// Plataforma de marshmallow que vai e volta entre dois pontos.
/// Expõe a própria velocidade para a personagem acompanhar o movimento.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    public Vector3 offset = new Vector3(5f, 0f, 0f);
    public float speed = 2f;
    public float waitTime = 0.6f;

    public Vector2 Velocity { get; private set; }

    Rigidbody2D rb;
    Vector2 pointA, pointB;
    bool goingToB = true;
    float wait;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        pointA = transform.position;
        pointB = pointA + (Vector2)offset;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (wait > 0f) { wait -= dt; Velocity = Vector2.zero; return; }

        Vector2 target = goingToB ? pointB : pointA;
        Vector2 next = Vector2.MoveTowards(rb.position, target, speed * dt);
        Velocity = (next - rb.position) / dt;
        rb.MovePosition(next);

        if ((next - target).sqrMagnitude < 0.0001f)
        {
            goingToB = !goingToB;
            wait = waitTime;
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Vector3 a = Application.isPlaying ? (Vector3)pointA : transform.position;
        Gizmos.DrawLine(a, a + offset);
        Gizmos.DrawWireCube(a + offset, new Vector3(3f, 0.5f, 0f));
    }
}
