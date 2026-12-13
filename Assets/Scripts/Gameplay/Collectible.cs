using UnityEngine;

namespace SugarRushGirl
{
    public enum CollectibleType { Star, Gem, Heart, MagicBow }

    [RequireComponent(typeof(Collider2D))]
    public class Collectible : MonoBehaviour
    {
        [SerializeField] CollectibleType type = CollectibleType.Star;
        [SerializeField] float bobAmplitude = 0.08f;
        [SerializeField] float bobSpeed = 3f;

        const string MagicBowMessage = "Você recuperou o LAÇO MÁGICO!\nAperte ESPAÇO no ar para dar um PULO DUPLO.";

        public CollectibleType Type => type;

        Vector3 basePosition;
        bool collected;

        void Start() => basePosition = transform.position;

        void Update()
        {
            float offset = Mathf.Sin(Time.time * bobSpeed + basePosition.x) * bobAmplitude;
            transform.position = basePosition + Vector3.up * offset;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || !other.CompareTag(Tags.Player)) return;
            collected = true;

            Color color = ApplyEffect();
            SparkleFX.Burst(transform.position, color, type == CollectibleType.Star ? 6 : 14);
            Destroy(gameObject);
        }

        Color ApplyEffect()
        {
            var gm = GameManager.Instance;
            var audio = AudioManager.Instance;

            switch (type)
            {
                case CollectibleType.Gem:
                    gm.AddGem();
                    if (LevelInfo.Current != null) LevelInfo.Current.RegisterGem();
                    audio.Play(Sfx.Gem);
                    return new Color(0.75f, 0.5f, 1f);
                case CollectibleType.Heart:
                    gm.AddLife();
                    audio.Play(Sfx.Heart, 0f);
                    return new Color(1f, 0.4f, 0.5f);
                case CollectibleType.MagicBow:
                    gm.UnlockDoubleJump();
                    audio.Play(Sfx.PowerUp, 0f);
                    if (HUDController.Instance != null) HUDController.Instance.ShowMessage(MagicBowMessage, 6f);
                    return new Color(1f, 0.5f, 0.8f);
                default:
                    gm.AddStar();
                    audio.Play(Sfx.Star);
                    return new Color(1f, 0.9f, 0.3f);
            }
        }
    }
}
