using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using static SugarRushGirl.EditorTools.UIFactory;

namespace SugarRushGirl.EditorTools
{
    static class SceneFactory
    {
        const string ScenesFolder = "Assets/Scenes";
        const float OrthoSize = 5.6f;
        const float HalfWidth = OrthoSize * 16f / 9f;
        const float CameraHeightOffset = 1.2f;
        const float KillY = -3f;
        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        static readonly Vector2 TopRight = new Vector2(1f, 1f);
        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
        static readonly Vector2 MiddleLeft = new Vector2(0f, 0.5f);
        static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        static readonly Vector2 BottomLeft = Vector2.zero;

        public static void CreateAll(GameAssets assets)
        {
            EditorUtil.EnsureFolder(ScenesFolder);
            LoadResources();

            var paths = new List<string> { CreateMainMenu() };
            paths.AddRange(LevelDefinitions.All.Select(def => CreateLevel(def, assets)));
            paths.Add(CreateEndScreen(Scenes.GameOver, false));
            paths.Add(CreateEndScreen(Scenes.Victory, true));
            EditorBuildSettings.scenes = paths.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        }

        static Scene NewScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static string Save(Scene scene, string name)
        {
            string path = $"{ScenesFolder}/{name}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        static Camera CreateCamera(Vector3 position, Color tint, float levelWidth, bool parallax)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = position;
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = OrthoSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.86f, 0.76f, 1f);
            go.AddComponent<AudioListener>();

            var sky = new GameObject("BG_Sky");
            sky.transform.SetParent(go.transform, false);
            sky.transform.localPosition = new Vector3(0f, 0f, 20f);
            sky.transform.localScale = Vector3.one * 1.08f;
            AssetFactory.AddSprite(sky, EditorUtil.LoadSprite("Background/bg_sky"), -100).color = tint;

            float width = levelWidth * 2f + 40f;
            CreateBackgroundLayer("BG_Clouds", "Background/bg_clouds", -90, new Vector3(position.x, position.y, 15f), width, 0.8f, 0.95f, tint, parallax);
            CreateBackgroundLayer("BG_Hills", "Background/bg_hills", -80, new Vector3(position.x, position.y - 0.4f, 10f), width, 0.5f, 0.85f, tint, parallax);
            return camera;
        }

        static void CreateBackgroundLayer(string name, string spritePath, int order, Vector3 position, float width,
                                          float factorX, float factorY, Color tint, bool parallax)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var sprite = EditorUtil.LoadSprite(spritePath);
            var sr = AssetFactory.AddSprite(go, sprite, order);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(width, sprite.bounds.size.y);
            sr.color = tint;
            if (parallax) EditorUtil.Set(go.AddComponent<ParallaxLayer>(), ("factorX", factorX), ("factorY", factorY));
        }

        static Tilemap CreateTilemap(Transform grid, string name, int layer, int order)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(grid, false);
            var tilemap = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = order;
            return tilemap;
        }

        static void AddSolidCollider(Tilemap tilemap, PhysicsMaterial2D material, bool oneWay)
        {
            var go = tilemap.gameObject;
            go.AddComponent<TilemapCollider2D>().compositeOperation = Collider2D.CompositeOperation.Merge;
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;

            var composite = go.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            composite.sharedMaterial = material;
            if (!oneWay) return;

            composite.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
        }

        static GameObject Spawn(GameObject prefab, Vector3 position, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = position;
            return go;
        }

        static string CreateLevel(LevelDefinition def, GameAssets a)
        {
            var scene = NewScene();
            string[] rows = File.ReadAllLines(def.MapPath).Where(l => l.Length > 0).ToArray();
            int height = rows.Length, width = rows[0].Length;
            char At(int x, int y) => x < 0 || y < 0 || x >= width || y >= height ? '.' : rows[height - 1 - y][x];

            var grid = new GameObject("Grid").AddComponent<Grid>().transform;
            var ground = CreateTilemap(grid, "Ground", ProjectLayers.Ground, 0);
            var oneWay = CreateTilemap(grid, "Platforms_OneWay", ProjectLayers.OneWay, 1);
            var ladders = CreateTilemap(grid, "Ladders", ProjectLayers.Ladder, -1);
            var spikes = CreateTilemap(grid, "Spikes", ProjectLayers.Hazard, 2);
            spikes.gameObject.tag = Tags.Hazard;

            Tile groundTop = AssetFactory.LoadTile(TileNames.GroundTop);
            Tile groundFill = AssetFactory.LoadTile(TileNames.GroundFill);
            Tile platform = AssetFactory.LoadTile(TileNames.Platform);
            Tile ladder = AssetFactory.LoadTile(TileNames.Ladder);
            Tile spike = AssetFactory.LoadTile(TileNames.Spikes);

            var props = new GameObject("Props").transform;
            var items = new GameObject("Collectibles").transform;
            var enemies = new GameObject("Enemies").transform;
            Vector3 playerStart = new Vector3(2.5f, 3.5f, 0f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    char c = At(x, y);
                    var cell = new Vector3Int(x, y, 0);
                    var center = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    switch (c)
                    {
                        case '#': ground.SetTile(cell, At(x, y + 1) == '#' ? groundFill : groundTop); break;
                        case '=': oneWay.SetTile(cell, platform); break;
                        case 'H': ladders.SetTile(cell, ladder); break;
                        case '^': spikes.SetTile(cell, spike); break;
                        case '*': Spawn(a.Star, center, items); break;
                        case 'g': Spawn(a.Gem, center, items); break;
                        case 'h': Spawn(a.Heart, center, items); break;
                        case 'D': Spawn(a.MagicBow, center, items); break;
                        case 'c': Spawn(a.Cupcake, center, enemies); break;
                        case 'o': Spawn(a.Ghost, center, enemies); break;
                        case 'J': Spawn(a.Jelly, center, props); break;
                        case 'C': Spawn(a.Checkpoint, center, props); break;
                        case 'G': Spawn(a.Goal, new Vector3(x + 0.5f, y + 1f, 0f), props); break;
                        case 'P': playerStart = center; break;
                        case 'M':
                        case 'V':
                            SpawnMovingPlatform(a.MovingPlatform, new Vector3(x + 0.5f, y + 0.25f, 0f), props, c == 'V');
                            break;
                    }
                }
            }

            var noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(AssetFactory.NoFrictionPath);
            AddSolidCollider(ground, noFriction, false);
            AddSolidCollider(oneWay, noFriction, true);
            ladders.gameObject.AddComponent<TilemapCollider2D>().isTrigger = true;
            spikes.gameObject.AddComponent<TilemapCollider2D>().isTrigger = true;

            EditorUtil.Set(new GameObject(nameof(LevelInfo)).AddComponent<LevelInfo>(),
                ("levelNumber", def.Number),
                ("levelName", def.Name),
                ("hint", def.Hint),
                ("music", def.Music),
                ("killY", KillY),
                ("startsWithDoubleJump", def.StartsWithDoubleJump),
                ("levelWidth", (float)width));

            var minBounds = new Vector2(HalfWidth, OrthoSize);
            var maxBounds = new Vector2(width - HalfWidth, height - OrthoSize + 2f);
            var cameraPosition = new Vector3(
                Mathf.Clamp(playerStart.x, minBounds.x, maxBounds.x),
                Mathf.Clamp(playerStart.y + CameraHeightOffset, minBounds.y, maxBounds.y),
                -10f);
            var camera = CreateCamera(cameraPosition, def.Tint, width, true);
            var player = Spawn(a.Player, playerStart, null);
            EditorUtil.Set(camera.gameObject.AddComponent<CameraFollow>(),
                ("target", player.transform),
                ("minBounds", minBounds),
                ("maxBounds", maxBounds));

            CreateHud(camera);
            return Save(scene, def.SceneName);
        }

        static void SpawnMovingPlatform(GameObject prefab, Vector3 position, Transform parent, bool vertical)
        {
            var platform = Spawn(prefab, position, parent).GetComponent<MovingPlatform>();
            EditorUtil.Set(platform,
                ("offset", vertical ? new Vector3(0f, 6f, 0f) : new Vector3(5f, 0f, 0f)),
                ("speed", vertical ? 1.8f : 2.2f));
            PrefabUtility.RecordPrefabInstancePropertyModifications(platform);
        }

        static void CreateHud(Camera camera)
        {
            var canvas = CreateCanvas("HUD", camera).transform;
            var hud = canvas.gameObject.AddComponent<HUDController>();

            var status = Panel(canvas, "StatusPanel", TopLeft, new Vector2(400f, -75f), new Vector2(760f, 115f)).transform;
            CreateImage(status, "LivesIcon", EditorUtil.Frames("Collectibles/heart_pulse")[0], MiddleLeft, new Vector2(60f, 0f), new Vector2(70f, 70f));
            var lives = Label(status, "Lives", "x 3", 44, Plum, TextAnchor.MiddleCenter, MiddleLeft, new Vector2(150f, 0f), new Vector2(120f, 80f), false);
            CreateImage(status, "StarsIcon", EditorUtil.Frames("Collectibles/star_spin")[0], MiddleLeft, new Vector2(250f, 0f), new Vector2(70f, 70f));
            var stars = Label(status, "Stars", "0", 44, Plum, TextAnchor.MiddleCenter, MiddleLeft, new Vector2(340f, 0f), new Vector2(120f, 80f), false);
            CreateImage(status, "GemsIcon", EditorUtil.Frames("Collectibles/gem_shine")[0], MiddleLeft, new Vector2(440f, 0f), new Vector2(70f, 70f));
            var gems = Label(status, "Gems", "0/3", 44, Plum, TextAnchor.MiddleCenter, MiddleLeft, new Vector2(540f, 0f), new Vector2(130f, 80f), false);
            var doubleJump = CreateImage(status, "DoubleJumpIcon", EditorUtil.Frames("Collectibles/magicbow")[0], MiddleLeft, new Vector2(670f, 0f), new Vector2(90f, 90f));

            var levelName = Label(canvas, "LevelName", "Fase 1", 40, Color.white, TextAnchor.MiddleCenter, TopCenter, new Vector2(240f, -75f), new Vector2(720f, 80f));
            var score = Label(canvas, "Score", "Pontos 000000", 46, Color.white, TextAnchor.MiddleRight, TopRight, new Vector2(-40f, -75f), new Vector2(440f, 80f), true, new Vector2(1f, 0.5f));
            var message = Label(canvas, "Message", "", 46, Color.white, TextAnchor.MiddleCenter, Middle, new Vector2(0f, 200f), new Vector2(1600f, 260f));
            Label(canvas, "Shortcuts", "Esc: pausa    M: som", 28, Color.white, TextAnchor.MiddleLeft, BottomLeft, new Vector2(30f, 40f), new Vector2(600f, 50f), true, new Vector2(0f, 0.5f));

            var pause = Dim(canvas, "PausePanel", 0.55f).transform;
            var pauseBox = Panel(pause, "Box", Middle, Vector2.zero, new Vector2(900f, 640f)).transform;
            Label(pauseBox, "Title", "Pausado", 90, Pink, TextAnchor.MiddleCenter, TopCenter, new Vector2(0f, -100f), new Vector2(800f, 120f));
            Label(pauseBox, "Controls", "A/D: andar   SHIFT: correr   ESPAÇO: pular\nW/S: escadas   Esc: continuar", 34, Plum, TextAnchor.MiddleCenter,
                  Middle, new Vector2(0f, 40f), new Vector2(820f, 140f), false);
            CreateButton(pauseBox, "Continuar", BottomCenter, new Vector2(0f, 220f), new Vector2(520f, 105f), hud.Resume);
            CreateButton(pauseBox, "Menu", BottomCenter, new Vector2(0f, 95f), new Vector2(520f, 105f), hud.BackToMenu);

            var complete = Panel(canvas, "CompletePanel", Middle, new Vector2(0f, 40f), new Vector2(950f, 320f));
            var completeText = Label(complete.transform, "Text", "Fase concluída!", 70, Pink, TextAnchor.MiddleCenter, Middle, Vector2.zero, new Vector2(900f, 300f));

            EditorUtil.Set(hud,
                ("livesText", lives), ("starsText", stars), ("gemsText", gems), ("scoreText", score),
                ("levelText", levelName), ("doubleJumpIcon", doubleJump.gameObject), ("messageText", message),
                ("pausePanel", pause.gameObject), ("completePanel", complete.gameObject), ("completeText", completeText));
        }

        static string CreateMainMenu()
        {
            var scene = NewScene();
            var camera = CreateCamera(new Vector3(10f, OrthoSize, -10f), Color.white, 20f, false);
            var canvas = CreateCanvas("Canvas", camera).transform;
            var menu = canvas.gameObject.AddComponent<MainMenu>();

            var title = Label(canvas, "Title", "Sugar Rush Girl", 150, Pink, TextAnchor.MiddleCenter, TopCenter, new Vector2(0f, -180f), new Vector2(1700f, 200f));
            title.GetComponent<Outline>().effectDistance = new Vector2(6f, -6f);
            Label(canvas, "Subtitle", "Lila e o Laço Mágico", 56, Color.white, TextAnchor.MiddleCenter, TopCenter, new Vector2(0f, -320f), new Vector2(1400f, 80f));
            var girl = CreateImage(canvas, "Lila", EditorUtil.LoadSprite("UI/menu_girl"), Middle, new Vector2(-480f, -110f), new Vector2(400f, 400f));

            var buttonSize = new Vector2(560f, 115f);
            CreateButton(canvas, "Jogar", Middle, new Vector2(260f, 20f), buttonSize, menu.Play);
            CreateButton(canvas, "Como Jogar", Middle, new Vector2(260f, -120f), buttonSize, menu.ToggleHowTo);
            CreateButton(canvas, "Sair", Middle, new Vector2(260f, -260f), buttonSize, menu.Quit);
            var highScore = Label(canvas, "HighScore", "Recorde: 0", 44, Color.white, TextAnchor.MiddleCenter, BottomCenter, new Vector2(260f, 150f), new Vector2(800f, 70f));
            Label(canvas, "Credits", "UniFECAF • Game Development • Arte, música e efeitos originais", 28, Color.white, TextAnchor.MiddleCenter,
                  BottomCenter, new Vector2(0f, 45f), new Vector2(1600f, 50f));

            var howTo = Dim(canvas, "HowToPanel", 0.6f).transform;
            var box = Panel(howTo, "Box", Middle, Vector2.zero, new Vector2(1500f, 900f)).transform;
            Label(box, "Title", "Como Jogar", 80, Pink, TextAnchor.MiddleCenter, TopCenter, new Vector2(0f, -85f), new Vector2(1300f, 110f));
            Label(box, "Story", LevelDefinitions.Story, 38, Plum, TextAnchor.UpperCenter, TopCenter, new Vector2(0f, -250f), new Vector2(1300f, 180f), false);
            Label(box, "Controls", LevelDefinitions.Controls, 34, Plum, TextAnchor.UpperCenter, Middle, new Vector2(0f, -80f), new Vector2(1400f, 260f), false);
            CreateButton(box, "Voltar", BottomCenter, new Vector2(0f, 100f), new Vector2(480f, 105f), menu.ToggleHowTo);

            EditorUtil.Set(menu, ("howToPanel", howTo.gameObject), ("highScoreText", highScore), ("girlImage", girl.rectTransform));
            return Save(scene, Scenes.MainMenu);
        }

        static string CreateEndScreen(string sceneName, bool victory)
        {
            var scene = NewScene();
            var tint = victory ? Color.white : new Color(0.75f, 0.65f, 0.85f);
            var camera = CreateCamera(new Vector3(10f, OrthoSize, -10f), tint, 20f, false);
            var canvas = CreateCanvas("Canvas", camera).transform;
            var end = canvas.gameObject.AddComponent<EndScreen>();

            string titleText = victory ? "Você salvou o Reino Açucarado!" : "Fim de Jogo";
            var title = Label(canvas, "Title", titleText, victory ? 96 : 140, Pink, TextAnchor.MiddleCenter, TopCenter, new Vector2(0f, -170f), new Vector2(1800f, 200f));
            title.GetComponent<Outline>().effectDistance = new Vector2(5f, -5f);
            if (victory)
                Label(canvas, "Subtitle", "A Lila recuperou o Laço Mágico e os doces voltaram a sorrir.", 46, Color.white, TextAnchor.MiddleCenter,
                      TopCenter, new Vector2(0f, -300f), new Vector2(1700f, 80f));

            CreateImage(canvas, "Lila", EditorUtil.LoadSprite("UI/menu_girl"), Middle, new Vector2(-520f, -100f), new Vector2(340f, 340f));
            var box = Panel(canvas, "Box", Middle, new Vector2(200f, -40f), new Vector2(900f, 380f)).transform;
            var stats = Label(box, "Summary", "", 46, Plum, TextAnchor.MiddleCenter, Middle, Vector2.zero, new Vector2(860f, 360f), false);
            CreateButton(canvas, victory ? "Jogar de novo" : "Tentar de novo", BottomCenter, new Vector2(-90f, 150f), new Vector2(540f, 110f), end.PlayAgain);
            CreateButton(canvas, "Menu", BottomCenter, new Vector2(490f, 150f), new Vector2(380f, 110f), end.BackToMenu);

            EditorUtil.Set(end, ("victory", victory), ("statsText", stats));
            return Save(scene, sceneName);
        }
    }
}
