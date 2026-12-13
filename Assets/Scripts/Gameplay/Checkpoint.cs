using UnityEngine;

namespace SugarRushGirl
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] Sprite inactiveSprite;
        [SerializeField] Sprite activeSprite;

        bool activated;

        void Start() => GetComponent<SpriteRenderer>().sprite = inactiveSprite;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (activated || !other.CompareTag(Tags.Player)) return;
            activated = true;

            GetComponent<SpriteRenderer>().sprite = activeSprite;
            GameManager.Instance.SetCheckpoint(transform.position + Vector3.up * 0.1f);
            AudioManager.Instance.Play(Sfx.Checkpoint, 0f);
            SparkleFX.Burst(transform.position + Vector3.up * 0.3f, new Color(1f, 0.55f, 0.8f), 10);
            if (HUDController.Instance != null) HUDController.Instance.ShowMessage("Checkpoint salvo!", 2f);
        }
    }
}
