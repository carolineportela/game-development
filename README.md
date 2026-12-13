# Sugar Rush Girl — Lila e o Laço Mágico

Jogo de plataforma 2D feito na **Unity 6 (6000.3 LTS)** com **C#**, desenvolvido para a disciplina
**Game Development** da **UniFECAF**.

![Menu](Screenshots/01_menu.png)

## História

O Reino Açucarado está em perigo! A Bruxa Azeda roubou o **Laço Mágico** da pequena confeiteira **Lila**
e enfeitiçou os cupcakes e os fantasminhas de algodão-doce. Atravesse quatro terras de doces,
recupere o laço e chegue ao **Castelo de Caramelo**.

## Fases (dificuldade crescente)

| # | Fase | O que ensina / exige |
|---|------|----------------------|
| 1 | Vale do Chocolate | andar, correr, pular, plataformas simples, pisar em cupcakes |
| 2 | Torres de Bengala | escalar escadas, desviar de espinhos, **pegar o Laço Mágico (pulo duplo)** e usá-lo numa parede alta |
| 3 | Nuvens de Algodão-Doce | plataformas móveis (horizontal e elevador), gelatina que quica, fantasminhas que perseguem |
| 4 | Castelo de Caramelo | fase final que mistura tudo: fosso de espinhos, escadas, plataformas móveis, gelatina, inimigos |

Cada fase tem 3 gemas escondidas, estrelas, corações e checkpoints.

## Controles

| Ação | Teclas |
|------|--------|
| Andar | **A / D** ou **← / →** |
| Correr | segurar **Shift** |
| Pular | **Espaço** (segure para pular mais alto, solte para um pulo curto) |
| Pulo duplo | **Espaço** no ar (depois de pegar o Laço Mágico) |
| Escalar | **W / S** ou **↑ / ↓** perto de uma escada |
| Pausa | **Esc** ou **P** |
| Som liga/desliga | **M** |
| Menu | **Enter** para jogar |

## Mecânicas implementadas

- **Movimento**: aceleração e desaceleração, corrida, *coyote time* (pular logo após sair da beirada),
  *jump buffer* (o pulo apertado um pouco antes de tocar o chão vale), pulo variável e pulo duplo.
- **Escalada** em escadas de bengala doce (sem gravidade enquanto escala).
- **Detecção de chão** com `Physics2D.OverlapBox` nos pés e **aterrissagem suave** com `Physics2D.Raycast`
  (reduz a velocidade de queda perto do chão e solta poeira).
- **Inimigos**: cupcakes que patrulham e viram em paredes/beiradas (Raycast2D) e podem ser pisados;
  fantasminhas que flutuam, perseguem a personagem e não podem ser pisados.
- **Obstáculos**: espinhos de cristal de açúcar, buracos, plataformas *one-way* (Platform Effector 2D),
  plataformas móveis e gelatinas que lançam para o alto.
- **Coletáveis**: estrela (+10), gema (+50), coração (+1 vida, máx. 5), Laço Mágico (pulo duplo).
- **Checkpoints**, vidas, pontuação, recorde salvo com `PlayerPrefs`.
- **HUD** com vidas, estrelas, gemas da fase, pontos, nome da fase, ícone do pulo duplo,
  mensagens de dica, pausa e aviso de fase concluída.
- **Feedback**: brilhos ao coletar, contador que "pula" ao mudar, personagem pisca ao levar dano,
  câmera treme, sons para cada ação.
- **Câmera** com suavização, *look-ahead* e limites; fundo com **parallax** em 3 camadas.

## Estrutura do projeto

```
Assets/
  Art/                 sprites (personagem, inimigos, itens, tiles, cenário, UI)
  Resources/Audio/     trilhas e efeitos sonoros (carregados pelo AudioManager)
  Resources/FX/        sprites das partículas
  Levels/              mapas ASCII das fases (level1.txt ... level4.txt)
  Generated/           Tiles, AnimationClips, Animator Controllers, Prefabs (criados pelo GameBuilder)
  Scenes/              MainMenu, Level1-4, GameOver, Victory
  Scripts/             todo o código no namespace SugarRushGirl
    Core/              GameConstants (tags, layers, cenas, nomes de sons)
    Player/            PlayerController
    Enemies/           EnemyPatrol (cupcake), GhostEnemy
    Gameplay/          Collectible, MovingPlatform, BouncePad, Checkpoint, LevelGoal, SparkleFX
    Managers/          GameManager, AudioManager, LevelInfo
    Camera/            CameraFollow, ParallaxLayer
    UI/                HUDController, MainMenu, EndScreen
    Tools/             AutoShot e AutoTest (prints e testes automáticos), SimulatedInput, DevReport
    Editor/            GameBuilder, AssetFactory, SceneFactory, UIFactory, LevelDefinitions
Tools/                 scripts Python que geram sprites, áudio e mapas
Screenshots/           prints das telas e fases
```

## Como executar

**Versão pronta (Windows):** baixe/descompacte `SugarRushGirl_Windows.zip` e abra `SugarRushGirl.exe`.

**Pelo código-fonte:**
1. Instale a Unity **6000.3.17f1** (ou outra 6000.3 LTS) pelo Unity Hub.
2. No Hub: *Add → Add project from disk* e escolha esta pasta.
3. Abra a cena `Assets/Scenes/MainMenu.unity` e aperte **Play**.

**Remontar tudo do zero (opcional):**
1. `python Tools/build_assets.py` (precisa de Python 3 com `pillow` e `numpy`) regenera sprites, sons e mapas.
2. Na Unity, menu **Sugar Rush → 1. Gerar tudo** recria Tiles, animações, prefabs e cenas.
3. Menu **Sugar Rush → 2. Gerar executável Windows** cria `Build/SugarRushGirl/SugarRushGirl.exe`.

Para editar uma fase, altere o mapa em `Assets/Levels/levelN.txt` (a legenda está em `Tools/gen_levels.py`)
e rode o passo 2 de novo.

## Testes automáticos

O executável aceita dois modos de verificação, que gravam os resultados em `Screenshots/` ao lado do `.exe`:

```powershell
.\SugarRushGirl.exe -autotest   # 17 testes de jogabilidade (andar, pular, escada, pulo duplo, plataformas...)
.\SugarRushGirl.exe -autoshot   # tira os prints de todas as telas e fases
```

O último resultado está em [`Screenshots/autotest_log.txt`](Screenshots/autotest_log.txt).

## Prints

| | |
|---|---|
| ![Como jogar](Screenshots/02_como_jogar.png) | ![Fase 1](Screenshots/03_fase1_parte2.png) |
| ![Fase 2](Screenshots/04_fase2_parte2.png) | ![Fase 3](Screenshots/05_fase3_parte2.png) |
| ![Fase 4](Screenshots/06_fase4_parte3.png) | ![Vitória](Screenshots/09_vitoria.png) |

## Créditos

- Programação, design de fases e direção de arte: **Caroline Portela**
- Todos os sprites, a música e os efeitos sonoros são **originais**, gerados por código
  (scripts em `Tools/`, Python + Pillow + NumPy). Nenhum asset de terceiros foi usado.
- Fonte: fonte padrão da Unity (LegacyRuntime).
- Engine: Unity 6 • Linguagem: C#
