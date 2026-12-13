using UnityEngine;

/// <summary>Bandeirinha de checkpoint: ao cair num buraco, a Lila volta para cá.</summary>
public class Checkpoint : MonoBehaviour
{
    public Sprite inactiveSprite, activeSprite;
    bool activated;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (activated || !other.CompareTag("Player")) return;
        activated = true;
        GetComponent<SpriteRenderer>().sprite = activeSprite;
        GameManager.Instance.SetCheckpoint(transform.position + Vector3.up * 0.1f);
        AudioManager.Instance.Play("checkpoint", 0f);
        SparkleFX.Burst(transform.position + Vector3.up * 0.3f, new Color(1f, 0.55f, 0.8f), 10);
        if (HUDController.Instance != null) HUDController.Instance.ShowMessage("Checkpoint salvo!", 2f);
    }
}
