using UnityEngine;
using UnityEngine.UI;

/// <summary>Menu principal: Jogar, Como Jogar e Sair (botões ligados pelo evento OnClick).</summary>
public class MainMenu : MonoBehaviour
{
    public GameObject howToPanel;
    public Text highScoreText;
    public RectTransform girlImage;

    Vector2 girlBase;

    void Start()
    {
        Time.timeScale = 1f;
        AudioManager.Instance.PlayMusic("music_menu");
        highScoreText.text = "Recorde: " + GameManager.Instance.HighScore;
        howToPanel.SetActive(false);
        if (girlImage != null) girlBase = girlImage.anchoredPosition;
    }

    void Update()
    {
        if (girlImage != null)
            girlImage.anchoredPosition = girlBase + Vector2.up * Mathf.Sin(Time.time * 2f) * 14f;

        if (howToPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape)) ToggleHowTo();
        else if (!howToPanel.activeSelf && Input.GetKeyDown(KeyCode.Return)) Play();
    }

    public void Play()
    {
        AudioManager.Instance.Play("click", 0f);
        GameManager.Instance.NewGame();
    }

    public void ToggleHowTo()
    {
        AudioManager.Instance.Play("click", 0f);
        howToPanel.SetActive(!howToPanel.activeSelf);
    }

    public void Quit()
    {
        AudioManager.Instance.Play("click", 0f);
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
