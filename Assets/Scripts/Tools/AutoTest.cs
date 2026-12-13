using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SugarRushGirl
{
    public class AutoTest : MonoBehaviour
    {
        const string Flag = "-autotest";

        DevReport report;
        int passed, failed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (!DevReport.HasArgument(Flag)) return;
            var go = new GameObject(nameof(AutoTest));
            DontDestroyOnLoad(go);
            go.AddComponent<AutoTest>();
        }

        static PlayerController Player => PlayerController.Instance;
        static Vector3 Pos => Player.transform.position;

        IEnumerator Start()
        {
            report = new DevReport("autotest_log.txt");
            PlayerController.GodMode = true;
            SimulatedInput.Active = true;

            GameManager.Instance.NewGame();
            yield return Wait(1f);
            yield return TestMovement();
            yield return TestJump();
            yield return TestCollectStar();
            yield return TestStomp();
            yield return TestPit();

            GameManager.Instance.LoadLevel(1);
            yield return Wait(1f);
            yield return TestLadder();
            yield return TestDoubleJump();

            GameManager.Instance.LoadLevel(2);
            yield return Wait(1f);
            yield return TestJelly();
            yield return TestMovingPlatform();
            yield return TestElevator();

            for (int i = 0; i < Scenes.Levels.Length; i++)
                yield return TestLevelGoal(i);

            report.Write($"\nRESULTADO: {passed} passaram, {failed} falharam, {report.ErrorCount} erros/exceções");
            report.Dispose();
            Application.Quit();
        }

        IEnumerator TestMovement()
        {
            yield return Place(new Vector3(2.5f, 3.6f));
            float x0 = Pos.x;
            SimulatedInput.X = 1f;
            yield return Wait(1f);
            SimulatedInput.Reset();
            Check("Andar (1s ~5 un.)", Pos.x - x0 > 3.5f && Pos.x - x0 < 6f, $"dx={Pos.x - x0:F2}");

            yield return Place(new Vector3(2.5f, 3.6f));
            x0 = Pos.x;
            SimulatedInput.X = 1f;
            SimulatedInput.Run = true;
            yield return Wait(1f);
            SimulatedInput.Reset();
            Check("Correr com Shift (1s ~8,5 un.)", Pos.x - x0 > 6.5f, $"dx={Pos.x - x0:F2}");
        }

        IEnumerator TestJump()
        {
            yield return Place(new Vector3(5.5f, 3.6f));
            float y0 = Pos.y, maxY = y0;
            SimulatedInput.PressJump();
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                maxY = Mathf.Max(maxY, Pos.y);
                yield return null;
            }
            Check("Altura do pulo (~2,7 tiles)", maxY - y0 > 2.3f && maxY - y0 < 3.1f, $"h={maxY - y0:F2}");
            Check("Voltou ao chão após o pulo", Mathf.Abs(Pos.y - y0) < 0.2f, $"y={Pos.y:F2}");
        }

        IEnumerator TestCollectStar()
        {
            var star = FindObjectsByType<Collectible>(FindObjectsSortMode.None)
                .Where(c => c.Type == CollectibleType.Star)
                .OrderBy(c => c.transform.position.x)
                .First();
            int before = GameManager.Instance.Stars;
            yield return Place(star.transform.position);
            yield return Wait(0.3f);
            Check("Coletar estrela (+1 e +10 pts)", GameManager.Instance.Stars == before + 1, $"stars={GameManager.Instance.Stars}");
        }

        IEnumerator TestStomp()
        {
            var enemy = FindObjectsByType<EnemyPatrol>(FindObjectsSortMode.None).OrderBy(e => e.transform.position.x).First();
            int before = GameManager.Instance.EnemiesDefeated;
            yield return Place(enemy.transform.position + Vector3.up * 2.2f);
            yield return Wait(1.2f);
            Check("Pisar no cupcake derrota o inimigo", GameManager.Instance.EnemiesDefeated == before + 1,
                  $"derrotados={GameManager.Instance.EnemiesDefeated}");
        }

        IEnumerator TestPit()
        {
            yield return Place(new Vector3(31.9f, 3.6f));
            yield return Wait(1.5f);
            Check("Cair no buraco reposiciona a personagem", Pos.y > 2f && Pos.x < 31f, $"pos={Pos}");
        }

        IEnumerator TestLadder()
        {
            yield return Place(new Vector3(16.5f, 3.6f));
            SimulatedInput.Y = 1f;
            yield return Wait(2.5f);
            SimulatedInput.Y = 0f;
            SimulatedInput.X = 1f;
            yield return Wait(0.8f);
            SimulatedInput.Reset();
            yield return Wait(0.5f);
            Check("Escalar a escada até o topo da torre", Pos.y > 9f && Pos.x > 17f, $"pos={Pos}");
        }

        IEnumerator TestDoubleJump()
        {
            var bow = FindObjectsByType<Collectible>(FindObjectsSortMode.None).First(c => c.Type == CollectibleType.MagicBow);
            yield return Place(bow.transform.position);
            yield return Wait(0.3f);
            Check("Pegar o Laço Mágico libera o pulo duplo", GameManager.Instance.HasDoubleJump, "");

            yield return Place(new Vector3(41.5f, 3.6f));
            SimulatedInput.X = 1f;
            SimulatedInput.PressJump();
            yield return Wait(0.35f);
            SimulatedInput.PressJump();
            yield return Wait(0.55f);
            SimulatedInput.X = 0f;
            yield return Wait(1f);
            Check("Pulo duplo sobe a parede de 4 tiles", Pos.y > 7f && Pos.x > 45f, $"pos={Pos}");
        }

        IEnumerator TestJelly()
        {
            var jelly = FindFirstObjectByType<BouncePad>();
            yield return Place(jelly.transform.position + Vector3.up * 1.5f);
            float maxY = Pos.y;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                maxY = Mathf.Max(maxY, Pos.y);
                yield return null;
            }
            Check("Gelatina lança a personagem para o alto", maxY > jelly.transform.position.y + 5f, $"altura máx={maxY:F2}");
        }

        IEnumerator TestMovingPlatform()
        {
            var platform = FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).OrderBy(m => m.transform.position.x).First();
            yield return Place(platform.transform.position + Vector3.up * 0.8f);
            yield return Wait(0.4f);
            float playerStart = Pos.x, platformStart = platform.transform.position.x;
            yield return Wait(1.5f);
            float dPlatform = platform.transform.position.x - platformStart;
            float dPlayer = Pos.x - playerStart;
            Check("Personagem acompanha a plataforma móvel",
                  Mathf.Abs(dPlatform) > 0.5f && Mathf.Abs(dPlayer - dPlatform) < 0.3f && Pos.y > 3f,
                  $"plataforma dx={dPlatform:F2}, personagem dx={dPlayer:F2}");
        }

        IEnumerator TestElevator()
        {
            var elevator = FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).First(m => m.Offset.y > 0f);
            yield return Place(elevator.transform.position + Vector3.up * 0.8f);
            float maxY = Pos.y;
            for (float t = 0f; t < 5f; t += Time.deltaTime)
            {
                maxY = Mathf.Max(maxY, Pos.y);
                yield return null;
            }
            Check("Elevador de marshmallow sobe com a personagem", maxY > 9f, $"altura máx={maxY:F2}");
        }

        IEnumerator TestLevelGoal(int index)
        {
            GameManager.Instance.LoadLevel(index);
            yield return Wait(1f);
            var goal = FindFirstObjectByType<LevelGoal>();
            yield return Place(goal.transform.position + Vector3.left * 1.5f);
            SimulatedInput.X = 1f;
            yield return Wait(4f);
            SimulatedInput.Reset();

            string scene = SceneManager.GetActiveScene().name;
            string expected = index < Scenes.Levels.Length - 1 ? Scenes.Levels[index + 1] : Scenes.Victory;
            Check($"Pirulito da fase {index + 1} leva para {expected}", scene == expected, $"cena={scene}");
        }

        IEnumerator Place(Vector3 position)
        {
            SimulatedInput.Reset();
            Player.Teleport(position);
            yield return Wait(0.6f);
        }

        static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSeconds(seconds);
        }

        void Check(string name, bool ok, string detail)
        {
            if (ok) passed++;
            else failed++;
            report.Write($"{(ok ? "PASSOU" : "FALHOU")}  {name}  {detail}");
        }
    }
}
