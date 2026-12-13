using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// Teste automático de jogabilidade: abra o executável com "-autotest".
/// Simula o teclado e verifica se as mecânicas principais funcionam
/// (andar, correr, pular, escalar, pulo duplo, gelatina, plataforma móvel, pisar, coletar).
/// O resultado vai para Screenshots/autotest_log.txt.
/// </summary>
public class AutoTest : MonoBehaviour
{
    StreamWriter log;
    int passed, failed, errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (!Environment.GetCommandLineArgs().Contains("-autotest")) return;
        var go = new GameObject("AutoTest");
        DontDestroyOnLoad(go);
        go.AddComponent<AutoTest>();
    }

    PlayerController P => PlayerController.Instance;
    Vector3 Pos => P.transform.position;

    IEnumerator Start()
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
        Directory.CreateDirectory(folder);
        log = new StreamWriter(Path.Combine(folder, "autotest_log.txt"), false);
        Application.logMessageReceived += (c, s, t) => { if (t == LogType.Exception || t == LogType.Error) { errors++; Write($"[{t}] {c}\n{s}"); } };
        PlayerController.GodMode = true;
        SimulatedInput.Active = true;

        // ---------------- Fase 1 ----------------
        GameManager.Instance.NewGame();
        yield return Wait(1f);

        yield return Place(new Vector3(2.5f, 3.6f));
        float x0 = Pos.x;
        SimulatedInput.X = 1f;
        yield return Wait(1f);
        SimulatedInput.Reset();
        Check("Andar (1s ~5 un.)", Pos.x - x0 > 3.5f && Pos.x - x0 < 6f, $"dx={Pos.x - x0:F2}");

        yield return Place(new Vector3(2.5f, 3.6f));
        x0 = Pos.x;
        SimulatedInput.X = 1f; SimulatedInput.Run = true;
        yield return Wait(1f);
        SimulatedInput.Reset();
        Check("Correr com Shift (1s ~8,5 un.)", Pos.x - x0 > 6.5f, $"dx={Pos.x - x0:F2}");

        yield return Place(new Vector3(5.5f, 3.6f));
        float y0 = Pos.y, maxY = y0;
        SimulatedInput.PressJump();
        for (float t = 0; t < 1.2f; t += Time.deltaTime) { maxY = Mathf.Max(maxY, Pos.y); yield return null; }
        Check("Altura do pulo (~2,7 tiles)", maxY - y0 > 2.3f && maxY - y0 < 3.1f, $"h={maxY - y0:F2}");
        Check("Voltou ao chão após o pulo", Mathf.Abs(Pos.y - y0) < 0.2f, $"y={Pos.y:F2}");

        // estrela
        var star = FindObjectsByType<Collectible>(FindObjectsSortMode.None).Where(c => c.type == CollectibleType.Star).OrderBy(c => c.transform.position.x).First();
        int stars = GameManager.Instance.Stars;
        yield return Place(star.transform.position);
        yield return Wait(0.3f);
        Check("Coletar estrela (+1 e +10 pts)", GameManager.Instance.Stars == stars + 1, $"stars={GameManager.Instance.Stars}");

        // pisar no cupcake
        var cup = FindObjectsByType<EnemyPatrol>(FindObjectsSortMode.None).OrderBy(e => e.transform.position.x).First();
        int stomps = GameManager.Instance.EnemiesDefeated;
        yield return Place(cup.transform.position + Vector3.up * 2.2f);
        yield return Wait(1.2f);
        Check("Pisar no cupcake derrota o inimigo", GameManager.Instance.EnemiesDefeated == stomps + 1, $"derrotados={GameManager.Instance.EnemiesDefeated}");

        // queda no buraco (modo teste volta ao início/checkpoint)
        yield return Place(new Vector3(31.9f, 3.6f));
        yield return Wait(1.5f);
        Check("Cair no buraco reposiciona a personagem", Pos.y > 2f && Pos.x < 31f, $"pos={Pos}");

        // ---------------- Fase 2 ----------------
        GameManager.Instance.LoadLevel(1);
        yield return Wait(1f);
        yield return Place(new Vector3(16.5f, 3.6f));
        SimulatedInput.Y = 1f;
        yield return Wait(2.5f);
        SimulatedInput.Y = 0f; SimulatedInput.X = 1f;
        yield return Wait(0.8f);
        SimulatedInput.Reset();
        yield return Wait(0.5f);
        Check("Escalar a escada até o topo da torre", Pos.y > 9f && Pos.x > 17f, $"pos={Pos}");

        var bow = FindObjectsByType<Collectible>(FindObjectsSortMode.None).First(c => c.type == CollectibleType.MagicBow);
        yield return Place(bow.transform.position);
        yield return Wait(0.3f);
        Check("Pegar o Laço Mágico libera o pulo duplo", GameManager.Instance.HasDoubleJump, "");

        yield return Place(new Vector3(41.5f, 3.6f));
        SimulatedInput.X = 1f;
        SimulatedInput.PressJump();
        yield return Wait(0.35f);
        SimulatedInput.PressJump();
        yield return Wait(0.55f);
        SimulatedInput.X = 0f;          // solta a seta em cima da parede
        yield return Wait(1f);
        Check("Pulo duplo sobe a parede de 4 tiles", Pos.y > 7f && Pos.x > 45f, $"pos={Pos}");

        // ---------------- Fase 3 ----------------
        GameManager.Instance.LoadLevel(2);
        yield return Wait(1f);
        var jelly = FindFirstObjectByType<BouncePad>();
        yield return Place(jelly.transform.position + Vector3.up * 1.5f);
        y0 = Pos.y; maxY = y0;
        for (float t = 0; t < 1.5f; t += Time.deltaTime) { maxY = Mathf.Max(maxY, Pos.y); yield return null; }
        Check("Gelatina lança a personagem para o alto", maxY > jelly.transform.position.y + 5f, $"altura máx={maxY:F2}");

        var plat = FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).OrderBy(m => m.transform.position.x).First();
        yield return Place(plat.transform.position + Vector3.up * 0.8f);
        yield return Wait(0.4f);
        x0 = Pos.x;
        float px0 = plat.transform.position.x;
        yield return Wait(1.5f);
        float dPlat = plat.transform.position.x - px0, dPlayer = Pos.x - x0;
        Check("Personagem acompanha a plataforma móvel", Mathf.Abs(dPlat) > 0.5f && Mathf.Abs(dPlayer - dPlat) < 0.3f && Pos.y > 3f,
              $"plataforma dx={dPlat:F2}, personagem dx={dPlayer:F2}");

        var elevator = FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None).First(m => m.offset.y > 0f);
        yield return Place(elevator.transform.position + Vector3.up * 0.8f);
        maxY = Pos.y;
        for (float t = 0; t < 5f; t += Time.deltaTime) { maxY = Mathf.Max(maxY, Pos.y); yield return null; }
        Check("Elevador de marshmallow sobe com a personagem", maxY > elevator.transform.position.y + 3f || maxY > 9f, $"altura máx={maxY:F2}");

        // ---------------- Fases 1-4: conclusão ----------------
        for (int i = 0; i < 4; i++)
        {
            GameManager.Instance.LoadLevel(i);
            yield return Wait(1f);
            var goal = FindFirstObjectByType<LevelGoal>();
            int level = GameManager.Instance.CurrentLevelIndex;
            yield return Place(goal.transform.position + Vector3.left * 1.5f);
            SimulatedInput.X = 1f;
            yield return Wait(4f);
            SimulatedInput.Reset();
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string expected = i < 3 ? GameManager.LevelScenes[i + 1] : "Victory";
            Check($"Pirulito da fase {i + 1} leva para {expected}", scene == expected, $"cena={scene}");
        }

        Write($"\nRESULTADO: {passed} passaram, {failed} falharam, {errors} erros/exceções");
        log.Close();
        Application.Quit();
    }

    IEnumerator Place(Vector3 p)
    {
        SimulatedInput.Reset();
        P.Teleport(p);
        yield return Wait(0.6f);
    }

    static IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

    void Check(string name, bool ok, string detail)
    {
        if (ok) passed++; else failed++;
        Write($"{(ok ? "PASSOU" : "FALHOU")}  {name}  {detail}");
    }

    void Write(string line) { log?.WriteLine(line); log?.Flush(); }
}
