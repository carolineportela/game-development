using UnityEngine;
using UnityEngine.UI;

/// <summary>Telas de Fim de Jogo e Vitória: mostra o resumo da partida.</summary>
public class EndScreen : MonoBehaviour
{
    public bool victory;
    public Text statsText;

    void Start()
    {
        var gm = GameManager.Instance;
        var audio = AudioManager.Instance;
        audio.StopMusic();
        audio.Play(victory ? "level_complete" : "game_over", 0f);
        if (victory) Invoke(nameof(StartMusic), 2.5f);

        statsText.text =
            $"Pontuação: {gm.Score}\n" +
            $"Estrelas: {gm.Stars}     Gemas: {gm.Gems}\n" +
            $"Cupcakes derrotados: {gm.EnemiesDefeated}\n" +
            (gm.NewRecord ? "NOVO RECORDE!" : $"Recorde: {gm.HighScore}");
    }

    void StartMusic() => AudioManager.Instance.PlayMusic("music_menu");

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return)) PlayAgain();
    }

    public void PlayAgain()
    {
        AudioManager.Instance.Play("click", 0f);
        GameManager.Instance.NewGame();
    }

    public void BackToMenu()
    {
        AudioManager.Instance.Play("click", 0f);
        GameManager.Instance.GoToMenu();
    }
}
