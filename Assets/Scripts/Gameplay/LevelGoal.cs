using System.Collections;
using UnityEngine;

namespace SugarRushGirl
{
    [RequireComponent(typeof(Collider2D))]
    public class LevelGoal : MonoBehaviour
    {
        [SerializeField] float delayBeforeNextLevel = 2.5f;

        bool finished;
        Vector3 baseScale;

        void Start() => baseScale = transform.localScale;

        void Update()
        {
            float pulse = 1f + Mathf.Sin(Time.time * 3f) * 0.04f;
            transform.localScale = new Vector3(baseScale.x * pulse, baseScale.y * pulse, 1f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (finished || !other.CompareTag(Tags.Player)) return;
            finished = true;
            StartCoroutine(FinishLevel(other.GetComponent<PlayerController>()));
        }

        IEnumerator FinishLevel(PlayerController player)
        {
            if (player != null) player.Celebrate();

            var audio = AudioManager.Instance;
            audio.StopMusic();
            audio.Play(Sfx.LevelComplete, 0f);

            for (int i = 0; i < 3; i++)
            {
                var offset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0f, 1f));
                SparkleFX.Burst(transform.position + offset, Color.HSVToRGB(Random.value, 0.4f, 1f), 12);
            }

            if (HUDController.Instance != null) HUDController.Instance.ShowLevelComplete();
            yield return new WaitForSeconds(delayBeforeNextLevel);
            GameManager.Instance.CompleteLevel();
        }
    }
}
