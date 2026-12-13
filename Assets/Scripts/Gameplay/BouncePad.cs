using UnityEngine;

namespace SugarRushGirl
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class BouncePad : MonoBehaviour
    {
        [SerializeField] float bounceForce = 20f;
        [SerializeField] Sprite idleSprite;
        [SerializeField] Sprite squashedSprite;

        const float SquashDuration = 0.15f;
        const float TopTolerance = 0.3f;

        SpriteRenderer sr;
        float squashTimer;

        void Awake() => sr = GetComponent<SpriteRenderer>();

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (!collision.collider.TryGetComponent(out PlayerController player)) return;
            if (player.transform.position.y <= transform.position.y + TopTolerance) return;

            player.Bounce(bounceForce);
            sr.sprite = squashedSprite;
            squashTimer = SquashDuration;
        }

        void Update()
        {
            if (squashTimer <= 0f) return;
            squashTimer -= Time.deltaTime;
            if (squashTimer <= 0f) sr.sprite = idleSprite;
        }
    }
}
