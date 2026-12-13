using System.Collections;
using UnityEngine;

/// <summary>Pirulito gigante no fim da fase.</summary>
public class LevelGoal : MonoBehaviour
{
    bool finished;
    Vector3 baseScale;

    void Start() => baseScale = transform.localScale;

    void Update()
    {
        float s = 1f + Mathf.Sin(Time.time * 3f) * 0.04f;
        transform.localScale = new Vector3(baseScale.x * s, baseScale.y * s, 1f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (finished || !other.CompareTag("Player")) return;
        finished = true;
        StartCoroutine(Finish(other.GetComponent<PlayerController>()));
    }

    IEnumerator Finish(PlayerController player)
    {
        if (player != null) player.Celebrate();
        AudioManager.Instance.StopMusic();
        AudioManager.Instance.Play("level_complete", 0f);
        for (int i = 0; i < 3; i++)
            SparkleFX.Burst(transform.position + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0f, 1f)), Color.HSVToRGB(Random.value, 0.4f, 1f), 12);
        if (HUDController.Instance != null) HUDController.Instance.ShowLevelComplete();
        yield return new WaitForSeconds(2.5f);
        GameManager.Instance.CompleteLevel();
    }
}
