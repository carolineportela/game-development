using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD da fase: vidas, estrelas, gemas, pontos, nome da fase, mensagens,
/// tela de pausa (Esc/P) e aviso de fase concluída.
/// </summary>
public class HUDController : MonoBehaviour
{
    public static HUDController Instance { get; private set; }

    public Text livesText, starsText, gemsText, scoreText, levelText, messageText, completeText;
    public GameObject doubleJumpIcon, pausePanel, completePanel;

    int lastLives = -1, lastStars = -1, lastGems = -1;
    float messageTimer;

    void Awake()
    {
        Instance = this;
        pausePanel.SetActive(false);
        completePanel.SetActive(false);
        SetAlpha(messageText, 0f);
    }

    void Start()
    {
        var level = LevelInfo.Current;
        if (level != null)
        {
            levelText.text = $"Fase {level.levelNumber} - {level.levelName}";
            if (!string.IsNullOrEmpty(level.hint)) ShowMessage(level.hint, 7f);
        }
    }

    void Update()
    {
        var gm = GameManager.Instance;
        var level = LevelInfo.Current;
        int gemsInLevel = level != null ? level.GemsCollected : gm.Gems;

        UpdateCounter(livesText, gm.Lives, ref lastLives, "x " + gm.Lives);
        UpdateCounter(starsText, gm.Stars, ref lastStars, gm.Stars.ToString());
        UpdateCounter(gemsText, gemsInLevel, ref lastGems, level != null ? $"{gemsInLevel}/{level.GemsTotal}" : gemsInLevel.ToString());
        scoreText.text = "Pontos " + gm.Score.ToString("D6");
        doubleJumpIcon.SetActive(gm.HasDoubleJump);

        if (messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            SetAlpha(messageText, Mathf.Clamp01(messageTimer));
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) TogglePause();
    }

    /// <summary>Atualiza um contador e faz ele "pular" (feedback visual) quando o valor muda.</summary>
    void UpdateCounter(Text text, int value, ref int last, string display)
    {
        if (value == last) return;
        text.text = display;
        if (last != -1) StartCoroutine(Punch(text.transform));
        last = value;
    }

    IEnumerator Punch(Transform t)
    {
        const float duration = 0.25f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            t.localScale = Vector3.one * (1f + 0.45f * Mathf.Sin(elapsed / duration * Mathf.PI));
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    public void ShowMessage(string message, float duration = 3f)
    {
        messageText.text = message;
        messageTimer = duration;
        SetAlpha(messageText, 1f);
    }

    static void SetAlpha(Text t, float a)
    {
        var c = t.color; c.a = a; t.color = c;
        var outline = t.GetComponent<Outline>();
        if (outline != null) { var oc = outline.effectColor; oc.a = a; outline.effectColor = oc; }
    }

    // ---------------- Pausa ----------------
    public void TogglePause()
    {
        if (completePanel.activeSelf) return;
        bool paused = !pausePanel.activeSelf;
        pausePanel.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
        AudioManager.Instance.Play("click", 0f);
    }

    public void Resume()
    {
        if (pausePanel.activeSelf) TogglePause();
    }

    public void BackToMenu()
    {
        AudioManager.Instance.Play("click", 0f);
        GameManager.Instance.GoToMenu();
    }

    public void ShowLevelComplete()
    {
        completePanel.SetActive(true);
        completeText.text = "Fase concluída!\n+200 pontos";
    }
}
