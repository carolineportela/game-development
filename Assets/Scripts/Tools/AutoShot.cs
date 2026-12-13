using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SugarRushGirl
{
    public class AutoShot : MonoBehaviour
    {
        const string Flag = "-autoshot";
        static readonly float[] LevelSpots = { 0.25f, 0.5f, 0.75f, 0.92f };

        DevReport report;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (!DevReport.HasArgument(Flag)) return;
            var go = new GameObject(nameof(AutoShot));
            DontDestroyOnLoad(go);
            go.AddComponent<AutoShot>();
        }

        IEnumerator Start()
        {
            report = new DevReport("autoshot_log.txt");
            PlayerController.GodMode = true;

            yield return Capture("01_menu", 1.5f);
            var menu = FindFirstObjectByType<MainMenu>();
            if (menu != null)
            {
                menu.ToggleHowTo();
                yield return Capture("02_como_jogar", 0.5f);
            }

            GameManager.Instance.NewGame();
            for (int i = 0; i < Scenes.Levels.Length; i++)
            {
                if (i > 0) GameManager.Instance.LoadLevel(i);
                yield return null;
                yield return CaptureLevel(i);
            }

            if (HUDController.Instance != null) HUDController.Instance.TogglePause();
            yield return Capture("07_pausa", 0.3f);
            Time.timeScale = 1f;

            GameManager.Instance.GameOver();
            yield return Capture("08_game_over", 1.2f);
            SceneManager.LoadScene(Scenes.Victory);
            yield return Capture("09_vitoria", 1.2f);

            report.Write($"Concluído. Erros/exceções: {report.ErrorCount}");
            report.Dispose();
            Application.Quit();
        }

        IEnumerator CaptureLevel(int index)
        {
            string prefix = $"{index + 3:00}_fase{index + 1}";
            yield return Capture($"{prefix}_inicio", 1.5f);

            var level = LevelInfo.Current;
            report.Write($"Fase {index + 1}: {level.LevelName}, gemas={level.GemsTotal}, largura={level.LevelWidth}");
            for (int s = 0; s < LevelSpots.Length; s++)
            {
                PlayerController.Instance.Teleport(FindSafeSpot(level.LevelWidth * LevelSpots[s]));
                yield return Capture($"{prefix}_parte{s + 1}", 1.2f);
            }
        }

        static Vector3 FindSafeSpot(float x)
        {
            int ground = LayerMask.GetMask(Layers.Ground);
            for (int dx = 0; dx < 20; dx++)
            {
                foreach (float px in new[] { x + dx, x - dx })
                {
                    float column = Mathf.Floor(px) + 0.5f;
                    RaycastHit2D hit = Physics2D.Raycast(new Vector2(column, 15.5f), Vector2.down, 20f, ground);
                    if (hit.collider != null && !hit.collider.TryGetComponent(out MovingPlatform _))
                        return new Vector3(column, hit.point.y + 0.55f, 0f);
                }
            }
            return new Vector3(x, 8f, 0f);
        }

        IEnumerator Capture(string fileName, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(DevReport.OutputFolder, fileName + ".png"));
            report.Write("print: " + fileName);
            yield return null;
            yield return null;
        }
    }
}
