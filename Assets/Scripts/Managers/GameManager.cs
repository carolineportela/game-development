using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Guarda o estado da partida (vidas, pontos, estrelas, gemas, pulo duplo, checkpoint)
/// e controla a troca de cenas. Sobrevive às trocas de cena com DontDestroyOnLoad.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static readonly string[] LevelScenes = { "Level1", "Level2", "Level3", "Level4" };
    public const int StartLives = 3;
    public const int MaxLives = 5;

    static GameManager instance;
    public static GameManager Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("GameManager");
                instance = go.AddComponent<GameManager>();
                DontDestroyOnLoad(go);   // preserva o objeto ao trocar de cena
            }
            return instance;
        }
    }

    public int Lives { get; private set; } = StartLives;
    public int Score { get; private set; }
    public int Stars { get; private set; }
    public int Gems { get; private set; }
    public int EnemiesDefeated { get; private set; }
    public bool HasDoubleJump { get; private set; }
    public int CurrentLevelIndex { get; private set; }
    public bool HasCheckpoint { get; private set; }
    public Vector3 CheckpointPosition { get; private set; }
    public bool NewRecord { get; private set; }

    public int HighScore => PlayerPrefs.GetInt("HighScore", 0);

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
    }

    // ---------------- Fluxo do jogo ----------------
    public void NewGame()
    {
        Lives = StartLives;
        Score = Stars = Gems = EnemiesDefeated = 0;
        HasDoubleJump = false;
        NewRecord = false;
        LoadLevel(0);
    }

    public void LoadLevel(int index)
    {
        CurrentLevelIndex = index;
        HasCheckpoint = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(LevelScenes[index]);
    }

    /// <summary>Chamado pelo LevelInfo de cada fase quando a cena começa.</summary>
    public void BeginLevel(LevelInfo info)
    {
        CurrentLevelIndex = info.levelNumber - 1;
        HasCheckpoint = false;
        if (info.startsWithDoubleJump) HasDoubleJump = true;  // o Laço Mágico continua com a Lila
    }

    public void CompleteLevel()
    {
        AddScore(200);
        SaveHighScore();
        int next = CurrentLevelIndex + 1;
        if (next < LevelScenes.Length) LoadLevel(next);
        else SceneManager.LoadScene("Victory");
    }

    public void GameOver()
    {
        SaveHighScore();
        Time.timeScale = 1f;
        SceneManager.LoadScene("GameOver");
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    // ---------------- Pontuação e itens ----------------
    public void AddScore(int amount) => Score += amount;
    public void AddStar() { Stars++; AddScore(10); }
    public void AddGem() { Gems++; AddScore(50); }
    public void AddStomp() { EnemiesDefeated++; AddScore(25); }

    public void AddLife()
    {
        if (Lives < MaxLives) Lives++;
        else AddScore(100);   // vidas cheias: vira pontos
    }

    public void LoseLife() => Lives = Mathf.Max(0, Lives - 1);

    public void UnlockDoubleJump()
    {
        HasDoubleJump = true;
        AddScore(100);
    }

    public void SetCheckpoint(Vector3 position)
    {
        HasCheckpoint = true;
        CheckpointPosition = position;
    }

    void SaveHighScore()
    {
        if (Score > HighScore)
        {
            PlayerPrefs.SetInt("HighScore", Score);
            PlayerPrefs.Save();
            NewRecord = true;
        }
    }
}
