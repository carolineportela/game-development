using UnityEngine;

public enum CollectibleType { Star, Gem, Heart, MagicBow }

/// <summary>
/// Item coletável. Ao encostar na Lila (OnTriggerEnter2D + CompareTag) soma no
/// GameManager, toca um som, solta brilhos e some.
/// </summary>
public class Collectible : MonoBehaviour
{
    public CollectibleType type = CollectibleType.Star;
    public float bobAmplitude = 0.08f;
    public float bobSpeed = 3f;

    Vector3 basePosition;
    bool taken;

    void Start() => basePosition = transform.position;

    void Update()
    {
        // flutua de leve para chamar atenção
        transform.position = basePosition + Vector3.up * Mathf.Sin(Time.time * bobSpeed + basePosition.x) * bobAmplitude;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || !other.CompareTag("Player")) return;
        taken = true;

        var gm = GameManager.Instance;
        var audio = AudioManager.Instance;
        Color color = Color.white;

        switch (type)
        {
            case CollectibleType.Star:
                gm.AddStar();
                audio.Play("star");
                color = new Color(1f, 0.9f, 0.3f);
                break;
            case CollectibleType.Gem:
                gm.AddGem();
                if (LevelInfo.Current != null) LevelInfo.Current.GemsCollected++;
                audio.Play("gem");
                color = new Color(0.75f, 0.5f, 1f);
                break;
            case CollectibleType.Heart:
                gm.AddLife();
                audio.Play("heart", 0f);
                color = new Color(1f, 0.4f, 0.5f);
                break;
            case CollectibleType.MagicBow:
                gm.UnlockDoubleJump();
                audio.Play("powerup", 0f);
                color = new Color(1f, 0.5f, 0.8f);
                if (HUDController.Instance != null)
                    HUDController.Instance.ShowMessage("Você recuperou o LAÇO MÁGICO!\nAperte ESPAÇO no ar para dar um PULO DUPLO.", 6f);
                break;
        }

        SparkleFX.Burst(transform.position, color, type == CollectibleType.Star ? 6 : 14);
        Destroy(gameObject);
    }
}
