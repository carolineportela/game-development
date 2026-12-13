using UnityEngine;

/// <summary>Gelatina que lança a Lila para o alto.</summary>
public class BouncePad : MonoBehaviour
{
    public float bounceForce = 20f;
    public Sprite idleSprite, squashedSprite;

    SpriteRenderer sr;
    float squashTimer;

    void Awake() => sr = GetComponent<SpriteRenderer>();

    void OnCollisionEnter2D(Collision2D c)
    {
        var player = c.collider.GetComponent<PlayerController>();
        if (player != null && player.transform.position.y > transform.position.y + 0.3f)
        {
            player.Bounce(bounceForce);
            sr.sprite = squashedSprite;
            squashTimer = 0.15f;
        }
    }

    void Update()
    {
        if (squashTimer > 0f)
        {
            squashTimer -= Time.deltaTime;
            if (squashTimer <= 0f) sr.sprite = idleSprite;
        }
    }
}
