using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SugarRushGirl
{
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Counters")]
        [SerializeField] Text livesText;
        [SerializeField] Text starsText;
        [SerializeField] Text gemsText;
        [SerializeField] Text scoreText;
        [SerializeField] Text levelText;
        [SerializeField] GameObject doubleJumpIcon;

        [Header("Messages")]
        [SerializeField] Text messageText;
        [SerializeField] float hintDuration = 7f;

        [Header("Panels")]
        [SerializeField] GameObject pausePanel;
        [SerializeField] GameObject completePanel;
        [SerializeField] Text completeText;

        const float PunchDuration = 0.25f;
        const float PunchStrength = 0.45f;

        int lastLives = -1, lastStars = -1, lastGems = -1;
        float messageTimer;
        Outline messageOutline;

        public bool IsPaused => pausePanel.activeSelf;

        void Awake()
        {
            Instance = this;
            messageOutline = messageText.GetComponent<Outline>();
            pausePanel.SetActive(false);
            completePanel.SetActive(false);
            SetMessageAlpha(0f);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            var level = LevelInfo.Current;
            if (level == null) return;
            levelText.text = $"Fase {level.LevelNumber} - {level.LevelName}";
            if (!string.IsNullOrEmpty(level.Hint)) ShowMessage(level.Hint, hintDuration);
        }

        void Update()
        {
            RefreshCounters();
            FadeMessage();
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) TogglePause();
        }

        void RefreshCounters()
        {
            var gm = GameManager.Instance;
            var level = LevelInfo.Current;
            int gems = level != null ? level.GemsCollected : gm.Gems;
            string gemsLabel = level != null ? $"{gems}/{level.GemsTotal}" : gems.ToString();

            UpdateCounter(livesText, gm.Lives, ref lastLives, $"x {gm.Lives}");
            UpdateCounter(starsText, gm.Stars, ref lastStars, gm.Stars.ToString());
            UpdateCounter(gemsText, gems, ref lastGems, gemsLabel);
            scoreText.text = $"Pontos {gm.Score:D6}";
            doubleJumpIcon.SetActive(gm.HasDoubleJump);
        }

        void UpdateCounter(Text label, int value, ref int lastValue, string display)
        {
            if (value == lastValue) return;
            label.text = display;
            if (lastValue != -1) StartCoroutine(Punch(label.transform));
            lastValue = value;
        }

        IEnumerator Punch(Transform target)
        {
            for (float t = 0f; t < PunchDuration; t += Time.unscaledDeltaTime)
            {
                target.localScale = Vector3.one * (1f + PunchStrength * Mathf.Sin(t / PunchDuration * Mathf.PI));
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        public void ShowMessage(string message, float duration = 3f)
        {
            messageText.text = message;
            messageTimer = duration;
            SetMessageAlpha(1f);
        }

        void FadeMessage()
        {
            if (messageTimer <= 0f) return;
            messageTimer -= Time.unscaledDeltaTime;
            SetMessageAlpha(Mathf.Clamp01(messageTimer));
        }

        void SetMessageAlpha(float alpha)
        {
            Color c = messageText.color;
            c.a = alpha;
            messageText.color = c;
            if (messageOutline == null) return;
            Color oc = messageOutline.effectColor;
            oc.a = alpha;
            messageOutline.effectColor = oc;
        }

        public void TogglePause()
        {
            if (completePanel.activeSelf) return;
            bool paused = !pausePanel.activeSelf;
            pausePanel.SetActive(paused);
            Time.timeScale = paused ? 0f : 1f;
            AudioManager.Instance.Play(Sfx.Click, 0f);
        }

        public void Resume()
        {
            if (IsPaused) TogglePause();
        }

        public void BackToMenu()
        {
            AudioManager.Instance.Play(Sfx.Click, 0f);
            GameManager.Instance.GoToMenu();
        }

        public void ShowLevelComplete()
        {
            completePanel.SetActive(true);
            completeText.text = "Fase concluída!\n+200 pontos";
        }
    }
}
