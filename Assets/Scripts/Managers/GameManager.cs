using UnityEngine;
using UnityEngine.SceneManagement;

namespace SugarRushGirl
{
    public class GameManager : MonoBehaviour
    {
        public const int StartLives = 3;
        public const int MaxLives = 5;

        const string HighScoreKey = "HighScore";
        const int StarPoints = 10;
        const int GemPoints = 50;
        const int StompPoints = 25;
        const int ExtraLifePoints = 100;
        const int PowerUpPoints = 100;
        const int LevelCompletePoints = 200;

        static GameManager instance;

        public static GameManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject(nameof(GameManager));
                    instance = go.AddComponent<GameManager>();
                    DontDestroyOnLoad(go);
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
        public int HighScore => PlayerPrefs.GetInt(HighScoreKey, 0);

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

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
            SceneManager.LoadScene(Scenes.Levels[index]);
        }

        public void BeginLevel(LevelInfo info)
        {
            CurrentLevelIndex = info.LevelNumber - 1;
            HasCheckpoint = false;
            if (info.StartsWithDoubleJump) HasDoubleJump = true;
        }

        public void CompleteLevel()
        {
            AddScore(LevelCompletePoints);
            SaveHighScore();
            int next = CurrentLevelIndex + 1;
            if (next < Scenes.Levels.Length) LoadLevel(next);
            else SceneManager.LoadScene(Scenes.Victory);
        }

        public void GameOver()
        {
            SaveHighScore();
            Time.timeScale = 1f;
            SceneManager.LoadScene(Scenes.GameOver);
        }

        public void GoToMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(Scenes.MainMenu);
        }

        public void AddScore(int amount) => Score += amount;

        public void AddStar()
        {
            Stars++;
            AddScore(StarPoints);
        }

        public void AddGem()
        {
            Gems++;
            AddScore(GemPoints);
        }

        public void AddStomp()
        {
            EnemiesDefeated++;
            AddScore(StompPoints);
        }

        public void AddLife()
        {
            if (Lives < MaxLives) Lives++;
            else AddScore(ExtraLifePoints);
        }

        public void LoseLife() => Lives = Mathf.Max(0, Lives - 1);

        public void UnlockDoubleJump()
        {
            HasDoubleJump = true;
            AddScore(PowerUpPoints);
        }

        public void SetCheckpoint(Vector3 position)
        {
            HasCheckpoint = true;
            CheckpointPosition = position;
        }

        void SaveHighScore()
        {
            if (Score <= HighScore) return;
            PlayerPrefs.SetInt(HighScoreKey, Score);
            PlayerPrefs.Save();
            NewRecord = true;
        }
    }
}
