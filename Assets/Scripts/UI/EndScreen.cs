using UnityEngine;
using UnityEngine.UI;

namespace SugarRushGirl
{
    public class EndScreen : MonoBehaviour
    {
        [SerializeField] bool victory;
        [SerializeField] Text statsText;
        [SerializeField] float musicDelay = 2.5f;

        void Start()
        {
            var audio = AudioManager.Instance;
            audio.StopMusic();
            audio.Play(victory ? Sfx.LevelComplete : Sfx.GameOver, 0f);
            if (victory) Invoke(nameof(StartMenuMusic), musicDelay);
            statsText.text = BuildSummary(GameManager.Instance);
        }

        static string BuildSummary(GameManager gm)
        {
            string record = gm.NewRecord ? "NOVO RECORDE!" : $"Recorde: {gm.HighScore}";
            return $"Pontuação: {gm.Score}\n" +
                   $"Estrelas: {gm.Stars}     Gemas: {gm.Gems}\n" +
                   $"Cupcakes derrotados: {gm.EnemiesDefeated}\n" +
                   record;
        }

        void StartMenuMusic() => AudioManager.Instance.PlayMusic(Music.Menu);

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Return)) PlayAgain();
        }

        public void PlayAgain()
        {
            AudioManager.Instance.Play(Sfx.Click, 0f);
            GameManager.Instance.NewGame();
        }

        public void BackToMenu()
        {
            AudioManager.Instance.Play(Sfx.Click, 0f);
            GameManager.Instance.GoToMenu();
        }
    }
}
