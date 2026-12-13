using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ferramenta de documentação: quando o executável é aberto com o argumento "-autoshot",
/// percorre o menu e as fases tirando prints automáticos (pasta Screenshots ao lado do .exe)
/// e registra qualquer erro em Screenshots/autoshot_log.txt. Em jogo normal não faz nada.
/// </summary>
public class AutoShot : MonoBehaviour
{
    string folder;
    StreamWriter log;
    int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (!Environment.GetCommandLineArgs().Contains("-autoshot")) return;
        var go = new GameObject("AutoShot");
        DontDestroyOnLoad(go);
        go.AddComponent<AutoShot>();
    }

    IEnumerator Start()
    {
        folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
        Directory.CreateDirectory(folder);
        log = new StreamWriter(Path.Combine(folder, "autoshot_log.txt"), false);
        Application.logMessageReceived += OnLog;
        PlayerController.GodMode = true;

        yield return Shot("01_menu", 1.5f);
        var menu = FindFirstObjectByType<MainMenu>();
        if (menu != null) { menu.ToggleHowTo(); yield return Shot("02_como_jogar", 0.5f); }

        GameManager.Instance.NewGame();
        for (int i = 0; i < GameManager.LevelScenes.Length; i++)
        {
            if (i > 0) GameManager.Instance.LoadLevel(i);
            yield return null;
            yield return Shot($"{i + 3:00}_fase{i + 1}_inicio", 1.5f);

            var level = LevelInfo.Current;
            var player = PlayerController.Instance;
            Write($"Fase {i + 1}: {level.levelName}, gemas={level.GemsTotal}, largura={level.levelWidth}");
            float[] spots = { 0.25f, 0.5f, 0.75f, 0.92f };
            for (int s = 0; s < spots.Length; s++)
            {
                Vector3 p = SafeSpot(level.levelWidth * spots[s]);
                player.Teleport(p);
                yield return Shot($"{i + 3:00}_fase{i + 1}_parte{s + 1}", 1.2f);
            }
        }

        if (HUDController.Instance != null) HUDController.Instance.TogglePause();
        yield return Shot("07_pausa", 0.3f);
        Time.timeScale = 1f;

        GameManager.Instance.GameOver();
        yield return Shot("08_game_over", 1.2f);
        SceneManager.LoadScene("Victory");
        yield return Shot("09_vitoria", 1.2f);

        Write($"Concluído. Erros/exceções: {errors}");
        log.Close();
        Application.Quit();
    }

    /// <summary>Procura um ponto com chão firme perto de x para posicionar a personagem.</summary>
    Vector3 SafeSpot(float x)
    {
        int ground = LayerMask.GetMask("Ground");
        for (int dx = 0; dx < 20; dx++)
        {
            foreach (float px in new[] { x + dx, x - dx })
            {
                var hit = Physics2D.Raycast(new Vector2(Mathf.Floor(px) + 0.5f, 15.5f), Vector2.down, 20f, ground);
                if (hit.collider != null && hit.collider.GetComponent<MovingPlatform>() == null)
                    return new Vector3(Mathf.Floor(px) + 0.5f, hit.point.y + 0.55f, 0f);
            }
        }
        return new Vector3(x, 8f, 0f);
    }

    IEnumerator Shot(string name, float wait)
    {
        yield return new WaitForSecondsRealtime(wait);
        yield return new WaitForEndOfFrame();
        string path = Path.Combine(folder, name + ".png");
        ScreenCapture.CaptureScreenshot(path);
        Write("print: " + name);
        yield return null;
        yield return null;
    }

    void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            errors++;
            Write($"[{type}] {condition}\n{stackTrace}");
        }
    }

    void Write(string line)
    {
        log?.WriteLine(line);
        log?.Flush();
    }
}
