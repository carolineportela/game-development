using UnityEngine;
using UnityEngine.UI;

namespace SugarRushGirl
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] GameObject howToPanel;
        [SerializeField] Text highScoreText;
        [SerializeField] RectTransform girlImage;
        [SerializeField] float bobHeight = 14f;
        [SerializeField] float bobSpeed = 2f;

        Vector2 girlBasePosition;

        void Start()
        {
            Time.timeScale = 1f;
            AudioManager.Instance.PlayMusic(Music.Menu);
            highScoreText.text = $"Recorde: {GameManager.Instance.HighScore}";
            howToPanel.SetActive(false);
            if (girlImage != null) girlBasePosition = girlImage.anchoredPosition;
        }

        void Update()
        {
            if (girlImage != null)
                girlImage.anchoredPosition = girlBasePosition + Vector2.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;

            if (howToPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape)) ToggleHowTo();
            else if (!howToPanel.activeSelf && Input.GetKeyDown(KeyCode.Return)) Play();
        }

        public void Play()
        {
            AudioManager.Instance.Play(Sfx.Click, 0f);
            GameManager.Instance.NewGame();
        }

        public void ToggleHowTo()
        {
            AudioManager.Instance.Play(Sfx.Click, 0f);
            howToPanel.SetActive(!howToPanel.activeSelf);
        }

        public void Quit()
        {
            AudioManager.Instance.Play(Sfx.Click, 0f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
