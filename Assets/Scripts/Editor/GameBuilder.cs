#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Monta o projeto inteiro a partir dos sprites, sons e mapas ASCII:
/// configura importação, cria Tiles, AnimationClips, Animator Controllers (com Blend Tree),
/// Prefabs e as cenas (Menu, 4 fases, Fim de Jogo e Vitória). Também gera o executável.
/// Menu do editor: "Sugar Rush".
/// </summary>
public static class GameBuilder
{
    const string Art = "Assets/Art";
    const string Gen = "Assets/Generated";
    const int PPU = 32;

    const int L_Ground = 6, L_OneWay = 7, L_Ladder = 8, L_Player = 9, L_Enemy = 10, L_Hazard = 11;

    class LevelDef
    {
        public int number; public string name, hint, music; public bool doubleJump; public Color tint;
        public LevelDef(int n, string name, string hint, string music, bool dj, Color tint)
        { number = n; this.name = name; this.hint = hint; this.music = music; doubleJump = dj; this.tint = tint; }
    }

    static readonly LevelDef[] Levels =
    {
        new LevelDef(1, "Vale do Chocolate",
            "A/D ou setas para andar, SHIFT para correr e ESPAÇO para pular.\nPule em cima dos cupcakes malvados!", "music_level", false, Color.white),
        new LevelDef(2, "Torres de Bengala",
            "Suba nas escadas de bengala com W/↑ (desça com S/↓).\nCuidado com os cristais de açúcar e procure o Laço Mágico!", "music_level", false, new Color(1f, 0.93f, 0.9f)),
        new LevelDef(3, "Nuvens de Algodão-Doce",
            "Plataformas de marshmallow se movem e gelatinas fazem quicar!\nFantasminhas não podem ser pisados: desvie deles.", "music_level", true, new Color(0.9f, 0.96f, 1f)),
        new LevelDef(4, "Castelo de Caramelo",
            "Fase final! Use tudo o que aprendeu\npara chegar ao pirulito gigante do castelo.", "music_castle", true, new Color(0.8f, 0.7f, 0.95f)),
    };

    // assets gerados (preenchidos em CreateAssets)
    static Tile tGroundTop, tGroundFill, tPlatform, tLadder, tSpikes;
    static GameObject pPlayer, pCupcake, pGhost, pStar, pGem, pHeart, pBow, pJelly, pMoving, pCheckpoint, pGoal;
    static PhysicsMaterial2D noFriction;
    static Sprite sButton, sPanel;
    static Font uiFont;

    // ======================================================================
    [MenuItem("Sugar Rush/1. Gerar tudo (assets, prefabs e cenas)")]
    public static void BuildAll()
    {
        SetupProject();
        ConfigureImporters();
        CreateAssets();
        CreateScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("[GameBuilder] Projeto montado com sucesso.");
    }

    [MenuItem("Sugar Rush/2. Gerar executável Windows")]
    public static void BuildWindows()
    {
        string exe = Path.GetFullPath("Build/SugarRushGirl/SugarRushGirl.exe");
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = exe,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[GameBuilder] Build: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, erros={report.summary.totalErrors}");
        if (report.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
    }

    /// <summary>Usado na linha de comando: monta tudo e gera o .exe.</summary>
    public static void BuildAllAndExe()
    {
        BuildAll();
        BuildWindows();
    }

    // ======================================================================
    // 1) Projeto: tags, layers e Player Settings
    static void SetupProject()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = tagManager.FindProperty("tags");
        foreach (var tag in new[] { "Enemy", "Ladder", "Hazard" })
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == tag) exists = true;
            if (!exists) { tags.InsertArrayElementAtIndex(tags.arraySize); tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag; }
        }
        var layers = tagManager.FindProperty("layers");
        var names = new Dictionary<int, string> { { L_Ground, "Ground" }, { L_OneWay, "OneWay" }, { L_Ladder, "Ladder" }, { L_Player, "Player" }, { L_Enemy, "Enemy" }, { L_Hazard, "Hazard" } };
        foreach (var kv in names) layers.GetArrayElementAtIndex(kv.Key).stringValue = kv.Value;
        tagManager.ApplyModifiedPropertiesWithoutUndo();

        PlayerSettings.companyName = "UniFECAF";
        PlayerSettings.productName = "Sugar Rush Girl";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        try { PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.show = false; } catch { }
    }

    // ======================================================================
    // 2) Importação de sprites e áudio
    static void ConfigureImporters()
    {
        AssetDatabase.Refresh();
        var pngs = Directory.GetFiles(Art, "*.png", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles("Assets/Resources/FX", "*.png"))
            .Select(p => p.Replace('\\', '/'));
        foreach (var path in pngs)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            bool background = path.Contains("/Background/");
            bool ui = path.Contains("/UI/ui_");
            ti.textureType = TextureImporterType.Sprite;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spritePixelsPerUnit = PPU;
            s.filterMode = FilterMode.Point;
            s.mipmapEnabled = false;
            s.alphaIsTransparency = true;
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteMeshType = background ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            s.wrapMode = background ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            s.spriteGenerateFallbackPhysicsShape = true;
            ti.SetTextureSettings(s);
            if (ui) ti.spriteBorder = new Vector4(16, 16, 16, 16);
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }

        foreach (var path in Directory.GetFiles("Assets/Resources/Audio", "*.wav").Select(p => p.Replace('\\', '/')))
        {
            var ai = (AudioImporter)AssetImporter.GetAtPath(path);
            var settings = ai.defaultSampleSettings;
            bool music = Path.GetFileName(path).StartsWith("music");
            settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = music ? 0.6f : 0.8f;
            ai.defaultSampleSettings = settings;
            ai.SaveAndReimport();
        }
    }

    static Sprite S(string rel)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{rel}.png");
        if (sp == null) Debug.LogError("Sprite não encontrado: " + rel);
        return sp;
    }

    static Sprite[] Frames(string rel)
    {
        var list = new List<Sprite>();
        for (int i = 0; ; i++)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{rel}_{i}.png");
            if (sp == null) break;
            list.Add(sp);
        }
        if (list.Count == 0) Debug.LogError("Frames não encontrados: " + rel);
        return list.ToArray();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static T Recreate<T>(T asset, string path) where T : Object
    {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    // ======================================================================
    // 3) Tiles, animações, controladores e prefabs
    static void CreateAssets()
    {
        foreach (var f in new[] { "Tiles", "Animations", "Prefabs", "Physics" }) EnsureFolder($"{Gen}/{f}");
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        sButton = S("UI/ui_button");
        sPanel = S("UI/ui_panel");

        noFriction = Recreate(new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f }, $"{Gen}/Physics/NoFriction.physicsMaterial2D");

        tGroundTop = MakeTile("GroundTop", S("Tiles/ground_top"), Tile.ColliderType.Grid);
        tGroundFill = MakeTile("GroundFill", S("Tiles/ground_fill"), Tile.ColliderType.Grid);
        tPlatform = MakeTile("CookiePlatform", S("Tiles/cookie_platform"), Tile.ColliderType.Grid);
        tLadder = MakeTile("Ladder", S("Tiles/ladder"), Tile.ColliderType.Grid);
        tSpikes = MakeTile("Spikes", S("Tiles/spikes"), Tile.ColliderType.Sprite);

        // ---- Animações da Lila ----
        var idle = Clip("Player_Idle", Frames("Player/player_idle"), 4, true);
        var walk = Clip("Player_Walk", Frames("Player/player_run"), 8, true);
        var run = Clip("Player_Run", Frames("Player/player_run"), 13, true);
        var jump = Clip("Player_Jump", Frames("Player/player_jump"), 1, false);
        var fall = Clip("Player_Fall", Frames("Player/player_fall"), 1, false);
        var climb = Clip("Player_Climb", Frames("Player/player_climb"), 6, true);
        var hurt = Clip("Player_Hurt", Frames("Player/player_hurt").Concat(Frames("Player/player_hurt")).ToArray(), 12, false);
        var playerCtrl = BuildPlayerAnimator(idle, walk, run, jump, fall, climb, hurt);

        // ---- Inimigos e itens ----
        var cupWalk = Clip("Cupcake_Walk", Frames("Enemies/cupcake_walk"), 4, true);
        var cupSquash = Clip("Cupcake_Squash", new[] { S("Enemies/cupcake_squash") }, 1, false);
        var cupCtrl = AnimatorController.CreateAnimatorControllerAtPathWithClip($"{Gen}/Animations/Cupcake.controller", cupWalk);
        cupCtrl.AddParameter("Die", AnimatorControllerParameterType.Trigger);
        var squashState = cupCtrl.layers[0].stateMachine.AddState("Squash");
        squashState.motion = cupSquash;
        var toSquash = cupCtrl.layers[0].stateMachine.AddAnyStateTransition(squashState);
        toSquash.hasExitTime = false; toSquash.duration = 0f; toSquash.canTransitionToSelf = false;
        toSquash.AddCondition(AnimatorConditionMode.If, 0, "Die");

        var ghostCtrl = SimpleController("Ghost", Clip("Ghost_Float", Frames("Enemies/ghost_float"), 5, true));
        var starCtrl = SimpleController("Star", Clip("Star_Spin", Frames("Collectibles/star_spin"), 8, true));
        var heartCtrl = SimpleController("Heart", Clip("Heart_Pulse", Frames("Collectibles/heart_pulse"), 3, true));
        var gemCtrl = SimpleController("Gem", Clip("Gem_Shine", Frames("Collectibles/gem_shine"), 3, true));
        var bowCtrl = SimpleController("MagicBow", Clip("MagicBow_Glow", Frames("Collectibles/magicbow"), 4, true));

        pPlayer = MakePlayerPrefab(playerCtrl);
        pCupcake = MakeCupcakePrefab(cupCtrl);
        pGhost = MakeGhostPrefab(ghostCtrl);
        pStar = MakeCollectible("Star", CollectibleType.Star, Frames("Collectibles/star_spin")[0], starCtrl);
        pGem = MakeCollectible("Gem", CollectibleType.Gem, Frames("Collectibles/gem_shine")[0], gemCtrl);
        pHeart = MakeCollectible("Heart", CollectibleType.Heart, Frames("Collectibles/heart_pulse")[0], heartCtrl);
        pBow = MakeCollectible("MagicBow", CollectibleType.MagicBow, Frames("Collectibles/magicbow")[0], bowCtrl);
        pJelly = MakeJellyPrefab();
        pMoving = MakeMovingPlatformPrefab();
        pCheckpoint = MakeCheckpointPrefab();
        pGoal = MakeGoalPrefab();
        AssetDatabase.SaveAssets();
    }

    static Tile MakeTile(string name, Sprite sprite, Tile.ColliderType collider)
    {
        var t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = sprite;
        t.colliderType = collider;
        return Recreate(t, $"{Gen}/Tiles/{name}.asset");
    }

    static AnimationClip Clip(string name, Sprite[] frames, float fps, bool loop)
    {
        var clip = new AnimationClip { frameRate = Mathf.Max(fps, 1f) };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return Recreate(clip, $"{Gen}/Animations/{name}.anim");
    }

    static AnimatorController SimpleController(string name, AnimationClip clip)
    {
        string path = $"{Gen}/Animations/{name}.controller";
        AssetDatabase.DeleteAsset(path);
        return AnimatorController.CreateAnimatorControllerAtPathWithClip(path, clip);
    }

    static AnimatorStateTransition Go(AnimatorState from, AnimatorState to)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0f;
        t.exitTime = 0f;
        return t;
    }

    static AnimatorController BuildPlayerAnimator(AnimationClip idle, AnimationClip walk, AnimationClip run, AnimationClip jump,
                                                  AnimationClip fall, AnimationClip climb, AnimationClip hurt)
    {
        string path = $"{Gen}/Animations/Player.controller";
        AssetDatabase.DeleteAsset(path);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("VelY", AnimatorControllerParameterType.Float);
        ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Climbing", AnimatorControllerParameterType.Bool);
        ac.AddParameter("ClimbSpeed", AnimatorControllerParameterType.Float);
        ac.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

        var sm = ac.layers[0].stateMachine;
        // Blend Tree: mistura parado / andando / correndo de acordo com a velocidade
        var loco = ac.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 4f);
        tree.AddChild(run, 8f);
        sm.defaultState = loco;

        var sJump = sm.AddState("Jump"); sJump.motion = jump;
        var sFall = sm.AddState("Fall"); sFall.motion = fall;
        var sClimb = sm.AddState("Climb"); sClimb.motion = climb;
        sClimb.speedParameter = "ClimbSpeed"; sClimb.speedParameterActive = true;
        var sHurt = sm.AddState("Hurt"); sHurt.motion = hurt;

        var t = Go(loco, sJump); t.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded"); t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VelY");
        t = Go(loco, sFall); t.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded"); t.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelY");
        t = Go(sJump, sFall); t.AddCondition(AnimatorConditionMode.Less, 0f, "VelY");
        t = Go(sJump, loco); t.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        t = Go(sFall, loco); t.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        t = Go(sClimb, loco); t.AddCondition(AnimatorConditionMode.IfNot, 0, "Climbing");

        var anyClimb = sm.AddAnyStateTransition(sClimb);
        anyClimb.hasExitTime = false; anyClimb.duration = 0f; anyClimb.canTransitionToSelf = false;
        anyClimb.AddCondition(AnimatorConditionMode.If, 0, "Climbing");

        var anyHurt = sm.AddAnyStateTransition(sHurt);
        anyHurt.hasExitTime = false; anyHurt.duration = 0f; anyHurt.canTransitionToSelf = false;
        anyHurt.AddCondition(AnimatorConditionMode.If, 0, "Hurt");
        var hurtOut = sHurt.AddTransition(loco);
        hurtOut.hasExitTime = true; hurtOut.exitTime = 1f; hurtOut.duration = 0f;
        return ac;
    }

    // ---------------- Prefabs ----------------
    static GameObject SavePrefab(GameObject go)
    {
        string path = $"{Gen}/Prefabs/{go.name}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static SpriteRenderer AddSprite(GameObject go, Sprite sprite, int order)
    {
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    static GameObject MakePlayerPrefab(RuntimeAnimatorController ctrl)
    {
        var go = new GameObject("Player") { tag = "Player", layer = L_Player };
        AddSprite(go, Frames("Player/player_idle")[0], 10);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3.2f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var col = go.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(0.5f, 0.92f);
        col.offset = new Vector2(0f, -0.04f);
        col.sharedMaterial = noFriction;
        go.AddComponent<Animator>().runtimeAnimatorController = ctrl;

        var groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(go.transform, false);
        groundCheck.transform.localPosition = new Vector3(0f, -0.5f, 0f);

        var pc = go.AddComponent<PlayerController>();
        pc.groundCheck = groundCheck.transform;
        pc.groundLayers = (1 << L_Ground) | (1 << L_OneWay);
        pc.ladderLayer = 1 << L_Ladder;
        return SavePrefab(go);
    }

    static GameObject MakeCupcakePrefab(RuntimeAnimatorController ctrl)
    {
        var go = new GameObject("Cupcake") { tag = "Enemy", layer = L_Enemy };
        AddSprite(go, Frames("Enemies/cupcake_walk")[0], 8);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.mass = 5f;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.62f, 0.82f);
        col.offset = new Vector2(0f, -0.09f);
        col.sharedMaterial = noFriction;
        go.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        go.AddComponent<EnemyPatrol>().groundLayers = (1 << L_Ground) | (1 << L_OneWay);
        return SavePrefab(go);
    }

    static GameObject MakeGhostPrefab(RuntimeAnimatorController ctrl)
    {
        var go = new GameObject("Ghost") { tag = "Enemy", layer = L_Enemy };
        AddSprite(go, Frames("Enemies/ghost_float")[0], 9);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.34f;
        col.isTrigger = true;
        go.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        go.AddComponent<GhostEnemy>();
        return SavePrefab(go);
    }

    static GameObject MakeCollectible(string name, CollectibleType type, Sprite sprite, RuntimeAnimatorController ctrl)
    {
        var go = new GameObject(name);
        AddSprite(go, sprite, 6);
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.3f;
        col.isTrigger = true;
        go.AddComponent<Animator>().runtimeAnimatorController = ctrl;
        go.AddComponent<Collectible>().type = type;
        if (type == CollectibleType.MagicBow) go.transform.localScale = Vector3.one * 1.6f;
        return SavePrefab(go);
    }

    static GameObject MakeJellyPrefab()
    {
        var go = new GameObject("Jelly") { layer = L_Ground };
        var frames = Frames("Props/jelly");
        AddSprite(go, frames[0], 5);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.88f, 0.47f);
        col.offset = new Vector2(0f, -0.26f);
        var bp = go.AddComponent<BouncePad>();
        bp.idleSprite = frames[0];
        bp.squashedSprite = frames[1];
        return SavePrefab(go);
    }

    static GameObject MakeMovingPlatformPrefab()
    {
        var go = new GameObject("MarshmallowPlatform") { layer = L_Ground };
        AddSprite(go, S("Props/marshmallow_platform"), 4);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(3f, 0.5f);
        go.AddComponent<MovingPlatform>();
        return SavePrefab(go);
    }

    static GameObject MakeCheckpointPrefab()
    {
        var go = new GameObject("Checkpoint");
        var frames = Frames("Props/checkpoint");
        AddSprite(go, frames[0], 4);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.8f, 1f);
        col.isTrigger = true;
        var cp = go.AddComponent<Checkpoint>();
        cp.inactiveSprite = frames[0];
        cp.activeSprite = frames[1];
        return SavePrefab(go);
    }

    static GameObject MakeGoalPrefab()
    {
        var go = new GameObject("LollipopGoal");
        AddSprite(go, S("Props/lollipop_goal"), 4);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.8f, 2f);
        col.isTrigger = true;
        go.AddComponent<LevelGoal>();
        return SavePrefab(go);
    }

    // ======================================================================
    // 4) Cenas
    static void CreateScenes()
    {
        EnsureFolder("Assets/Scenes");
        var paths = new List<string>();
        paths.Add(BuildMenuScene());
        foreach (var def in Levels) paths.Add(BuildLevelScene(def));
        paths.Add(BuildEndScene("GameOver", false));
        paths.Add(BuildEndScene("Victory", true));
        EditorBuildSettings.scenes = paths.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
    }

    static Scene NewScene() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

    static string SaveScene(Scene scene, string name)
    {
        string path = $"Assets/Scenes/{name}.unity";
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    const float OrthoSize = 5.6f;
    const float HalfWidth = OrthoSize * 16f / 9f;

    static Camera MakeCamera(Vector3 position, Color tint, float levelWidth, bool parallax)
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        go.transform.position = position;
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = OrthoSize;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.86f, 0.76f, 1f);
        go.AddComponent<AudioListener>();

        // céu preso à câmera (sempre ao fundo)
        var sky = new GameObject("BG_Sky");
        sky.transform.SetParent(go.transform, false);
        sky.transform.localPosition = new Vector3(0f, 0f, 20f);
        sky.transform.localScale = Vector3.one * 1.08f;
        AddSprite(sky, S("Background/bg_sky"), -100).color = tint;

        float width = levelWidth * 2f + 40f;
        MakeParallax("BG_Clouds", S("Background/bg_clouds"), -90, new Vector3(position.x, position.y, 15f), width, 0.8f, 0.95f, tint, parallax);
        MakeParallax("BG_Hills", S("Background/bg_hills"), -80, new Vector3(position.x, position.y - 0.4f, 10f), width, 0.5f, 0.85f, tint, parallax);
        return cam;
    }

    static void MakeParallax(string name, Sprite sprite, int order, Vector3 pos, float width, float fx, float fy, Color tint, bool parallax)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var sr = AddSprite(go, sprite, order);
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = new Vector2(width, sprite.bounds.size.y);
        sr.color = tint;
        if (parallax)
        {
            var p = go.AddComponent<ParallaxLayer>();
            p.factorX = fx;
            p.factorY = fy;
        }
    }

    static Tilemap MakeTilemap(Transform grid, string name, int layer, int order)
    {
        var go = new GameObject(name) { layer = layer };
        go.transform.SetParent(grid, false);
        var tm = go.AddComponent<Tilemap>();
        go.AddComponent<TilemapRenderer>().sortingOrder = order;
        return tm;
    }

    static void AddSolidCollider(Tilemap tm, bool oneWay)
    {
        var go = tm.gameObject;
        var tc = go.AddComponent<TilemapCollider2D>();
        tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var cc = go.AddComponent<CompositeCollider2D>();
        cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
        cc.sharedMaterial = noFriction;
        if (oneWay)
        {
            cc.usedByEffector = true;
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
        }
    }

    static GameObject Spawn(GameObject prefab, Vector3 pos, Transform parent)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = pos;
        return go;
    }

    static string BuildLevelScene(LevelDef def)
    {
        var scene = NewScene();
        string[] lines = File.ReadAllLines($"Assets/Levels/level{def.number}.txt").Where(l => l.Length > 0).ToArray();
        int h = lines.Length, w = lines[0].Length;
        char At(int x, int y) => (x < 0 || y < 0 || x >= w || y >= h) ? '.' : lines[h - 1 - y][x];

        var grid = new GameObject("Grid").AddComponent<Grid>().transform;
        var ground = MakeTilemap(grid, "Ground", L_Ground, 0);
        var oneWay = MakeTilemap(grid, "Platforms_OneWay", L_OneWay, 1);
        var ladders = MakeTilemap(grid, "Ladders", L_Ladder, -1);
        var spikes = MakeTilemap(grid, "Spikes", L_Hazard, 2);
        spikes.gameObject.tag = "Hazard";

        var objects = new GameObject("Objects").transform;
        var items = new GameObject("Collectibles").transform;
        var enemies = new GameObject("Enemies").transform;
        Vector3 playerStart = new Vector3(2.5f, 3.5f, 0f);

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char c = At(x, y);
                var cell = new Vector3Int(x, y, 0);
                var center = new Vector3(x + 0.5f, y + 0.5f, 0f);
                switch (c)
                {
                    case '#': ground.SetTile(cell, At(x, y + 1) == '#' ? tGroundFill : tGroundTop); break;
                    case '=': oneWay.SetTile(cell, tPlatform); break;
                    case 'H': ladders.SetTile(cell, tLadder); break;
                    case '^': spikes.SetTile(cell, tSpikes); break;
                    case '*': Spawn(pStar, center, items); break;
                    case 'g': Spawn(pGem, center, items); break;
                    case 'h': Spawn(pHeart, center, items); break;
                    case 'D': Spawn(pBow, center, items); break;
                    case 'c': Spawn(pCupcake, center, enemies); break;
                    case 'o': Spawn(pGhost, center, enemies); break;
                    case 'J': Spawn(pJelly, center, objects); break;
                    case 'C': Spawn(pCheckpoint, center, objects); break;
                    case 'G': Spawn(pGoal, new Vector3(x + 0.5f, y + 1f, 0f), objects); break;
                    case 'P': playerStart = center; break;
                    case 'M':
                    case 'V':
                        var mp = Spawn(pMoving, new Vector3(x + 0.5f, y + 0.25f, 0f), objects).GetComponent<MovingPlatform>();
                        mp.offset = c == 'M' ? new Vector3(5f, 0f, 0f) : new Vector3(0f, 6f, 0f);
                        mp.speed = c == 'M' ? 2.2f : 1.8f;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(mp);
                        break;
                }
            }

        AddSolidCollider(ground, false);
        AddSolidCollider(oneWay, true);
        var ladderCol = ladders.gameObject.AddComponent<TilemapCollider2D>();
        ladderCol.isTrigger = true;
        var spikeCol = spikes.gameObject.AddComponent<TilemapCollider2D>();
        spikeCol.isTrigger = true;

        // dados da fase
        var info = new GameObject("LevelInfo").AddComponent<LevelInfo>();
        info.levelNumber = def.number;
        info.levelName = def.name;
        info.hint = def.hint;
        info.music = def.music;
        info.startsWithDoubleJump = def.doubleJump;
        info.levelWidth = w;
        info.killY = -3f;

        // câmera
        float minX = HalfWidth, maxX = w - HalfWidth, minY = OrthoSize, maxY = h - OrthoSize + 2f;
        var camPos = new Vector3(Mathf.Clamp(playerStart.x, minX, maxX), Mathf.Clamp(playerStart.y + 1.2f, minY, maxY), -10f);
        var cam = MakeCamera(camPos, def.tint, w, true);
        var follow = cam.gameObject.AddComponent<CameraFollow>();
        follow.minX = minX; follow.maxX = maxX; follow.minY = minY; follow.maxY = maxY;

        var player = Spawn(pPlayer, playerStart, null);
        follow.target = player.transform;

        BuildHUD(cam);
        return SaveScene(scene, $"Level{def.number}");
    }

    // ======================================================================
    // 5) Interface (UGUI)
    static readonly Color Pink = new Color(1f, 0.45f, 0.72f);
    static readonly Color Plum = new Color(0.5f, 0.16f, 0.4f);

    static Canvas MakeCanvas(string name, Camera cam)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1f;
        canvas.sortingOrder = 100;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
        return canvas;
    }

    static RectTransform UI(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Stretch(string name, Transform parent)
    {
        var rt = UI(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align,
                      Vector2 anchor, Vector2 pos, Vector2 box, bool outline = true, Vector2? pivot = null)
    {
        var rt = UI(name, parent, anchor, pos, box, pivot);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = uiFont;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (outline)
        {
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = Plum;
            o.effectDistance = new Vector2(3f, -3f);
        }
        return t;
    }

    static Image Img(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, bool sliced = false)
    {
        var rt = UI(name, parent, anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.preserveAspect = !sliced;
        img.raycastTarget = false;
        return img;
    }

    static Image Dim(Transform parent, string name, float alpha)
    {
        var rt = Stretch(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0.25f, 0.05f, 0.25f, alpha);
        img.raycastTarget = true;
        return img;
    }

    static Button Btn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction action)
    {
        var img = Img(parent, "Botao_" + label, sButton, anchor, pos, size, true);
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        var colors = b.colors;
        colors.highlightedColor = new Color(1f, 0.88f, 0.96f);
        colors.pressedColor = new Color(0.85f, 0.7f, 0.82f);
        b.colors = colors;
        var t = Label(img.transform, "Texto", label, 46, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), size);
        UnityEventTools.AddPersistentListener(b.onClick, action);   // evento OnClick do botão
        return b;
    }

    static void BuildHUD(Camera cam)
    {
        var canvas = MakeCanvas("HUD", cam).transform;
        var hud = canvas.gameObject.AddComponent<HUDController>();
        Vector2 tl = new Vector2(0f, 1f);

        var panel = Img(canvas, "PainelStatus", sPanel, tl, new Vector2(400f, -75f), new Vector2(760f, 115f), true).transform;
        Img(panel, "IconeVida", Frames("Collectibles/heart_pulse")[0], new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(70f, 70f));
        hud.livesText = Label(panel, "Vidas", "x 3", 44, Plum, TextAnchor.MiddleCenter, new Vector2(0f, 0.5f), new Vector2(150f, 0f), new Vector2(120f, 80f), false);
        Img(panel, "IconeEstrela", Frames("Collectibles/star_spin")[0], new Vector2(0f, 0.5f), new Vector2(250f, 0f), new Vector2(70f, 70f));
        hud.starsText = Label(panel, "Estrelas", "0", 44, Plum, TextAnchor.MiddleCenter, new Vector2(0f, 0.5f), new Vector2(340f, 0f), new Vector2(120f, 80f), false);
        Img(panel, "IconeGema", Frames("Collectibles/gem_shine")[0], new Vector2(0f, 0.5f), new Vector2(440f, 0f), new Vector2(70f, 70f));
        hud.gemsText = Label(panel, "Gemas", "0/3", 44, Plum, TextAnchor.MiddleCenter, new Vector2(0f, 0.5f), new Vector2(540f, 0f), new Vector2(130f, 80f), false);
        hud.doubleJumpIcon = Img(panel, "IconePuloDuplo", Frames("Collectibles/magicbow")[0], new Vector2(0f, 0.5f), new Vector2(670f, 0f), new Vector2(90f, 90f)).gameObject;

        hud.levelText = Label(canvas, "NomeFase", "Fase 1", 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(240f, -75f), new Vector2(720f, 80f));
        hud.scoreText = Label(canvas, "Pontos", "Pontos 000000", 46, Color.white, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-40f, -75f), new Vector2(440f, 80f), true, new Vector2(1f, 0.5f));
        hud.messageText = Label(canvas, "Mensagem", "", 46, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(1600f, 260f));
        Label(canvas, "Atalhos", "Esc: pausa    M: som", 28, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(30f, 40f), new Vector2(600f, 50f), true, new Vector2(0f, 0.5f));

        // tela de pausa
        var pause = Dim(canvas, "PainelPausa", 0.55f).transform;
        var box = Img(pause, "Caixa", sPanel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 640f), true).transform;
        Label(box, "Titulo", "Pausado", 90, Pink, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(800f, 120f));
        Label(box, "Controles", "A/D: andar   SHIFT: correr   ESPAÇO: pular\nW/S: escadas   Esc: continuar", 34, Plum, TextAnchor.MiddleCenter,
              new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(820f, 140f), false);
        Btn(box, "Continuar", new Vector2(0.5f, 0f), new Vector2(0f, 220f), new Vector2(520f, 105f), hud.Resume);
        Btn(box, "Menu", new Vector2(0.5f, 0f), new Vector2(0f, 95f), new Vector2(520f, 105f), hud.BackToMenu);
        hud.pausePanel = pause.gameObject;

        // aviso de fase concluída
        var done = Img(canvas, "PainelConcluido", sPanel, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(950f, 320f), true);
        hud.completeText = Label(done.transform, "Texto", "Fase concluída!", 70, Pink, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 300f));
        hud.completePanel = done.gameObject;
    }

    const string Story =
        "O Reino Açucarado está em perigo! A Bruxa Azeda roubou o Laço Mágico da pequena confeiteira Lila " +
        "e enfeitiçou os cupcakes e os fantasminhas de algodão-doce. Atravesse quatro terras de doces, " +
        "recupere o laço e chegue ao Castelo de Caramelo!";

    const string Controls =
        "A/D ou ←/→: andar     SHIFT: correr     ESPAÇO: pular (segure para ir mais alto)\n" +
        "W/S ou ↑/↓: subir e descer escadas     Pule em cima dos cupcakes para derrotá-los\n" +
        "Estrela +10   •   Gema +50   •   Coração +1 vida   •   Laço Mágico: pulo duplo\n" +
        "Esc ou P: pausa     M: liga/desliga o som";

    static string BuildMenuScene()
    {
        var scene = NewScene();
        var cam = MakeCamera(new Vector3(10f, 5.6f, -10f), Color.white, 20f, false);
        var canvas = MakeCanvas("Canvas", cam).transform;
        var menu = canvas.gameObject.AddComponent<MainMenu>();

        var title = Label(canvas, "Titulo", "Sugar Rush Girl", 150, Pink, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(1700f, 200f));
        title.GetComponent<Outline>().effectDistance = new Vector2(6f, -6f);
        Label(canvas, "Subtitulo", "Lila e o Laço Mágico", 56, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -320f), new Vector2(1400f, 80f));
        menu.girlImage = Img(canvas, "Lila", S("UI/menu_girl"), new Vector2(0.5f, 0.5f), new Vector2(-480f, -110f), new Vector2(400f, 400f)).rectTransform;

        Btn(canvas, "Jogar", new Vector2(0.5f, 0.5f), new Vector2(260f, 20f), new Vector2(560f, 115f), menu.Play);
        Btn(canvas, "Como Jogar", new Vector2(0.5f, 0.5f), new Vector2(260f, -120f), new Vector2(560f, 115f), menu.ToggleHowTo);
        Btn(canvas, "Sair", new Vector2(0.5f, 0.5f), new Vector2(260f, -260f), new Vector2(560f, 115f), menu.Quit);
        menu.highScoreText = Label(canvas, "Recorde", "Recorde: 0", 44, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(260f, 150f), new Vector2(800f, 70f));
        Label(canvas, "Creditos", "UniFECAF • Game Development • Arte, música e efeitos originais", 28, Color.white, TextAnchor.MiddleCenter,
              new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(1600f, 50f));

        var how = Dim(canvas, "PainelComoJogar", 0.6f).transform;
        var box = Img(how, "Caixa", sPanel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 900f), true).transform;
        Label(box, "Titulo", "Como Jogar", 80, Pink, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -85f), new Vector2(1300f, 110f));
        Label(box, "Historia", Story, 38, Plum, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(1300f, 180f), false);
        Label(box, "Controles", Controls, 34, Plum, TextAnchor.UpperCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -80f), new Vector2(1400f, 260f), false);
        Btn(box, "Voltar", new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(480f, 105f), menu.ToggleHowTo);
        menu.howToPanel = how.gameObject;

        return SaveScene(scene, "MainMenu");
    }

    static string BuildEndScene(string name, bool victory)
    {
        var scene = NewScene();
        var cam = MakeCamera(new Vector3(10f, 5.6f, -10f), victory ? Color.white : new Color(0.75f, 0.65f, 0.85f), 20f, false);
        var canvas = MakeCanvas("Canvas", cam).transform;
        var end = canvas.gameObject.AddComponent<EndScreen>();
        end.victory = victory;

        Label(canvas, "Titulo", victory ? "Você salvou o Reino Açucarado!" : "Fim de Jogo", victory ? 96 : 140, Pink, TextAnchor.MiddleCenter,
              new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1800f, 200f)).GetComponent<Outline>().effectDistance = new Vector2(5f, -5f);
        if (victory)
            Label(canvas, "Sub", "A Lila recuperou o Laço Mágico e os doces voltaram a sorrir.", 46, Color.white, TextAnchor.MiddleCenter,
                  new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(1700f, 80f));

        Img(canvas, "Lila", S("UI/menu_girl"), new Vector2(0.5f, 0.5f), new Vector2(-520f, -100f), new Vector2(340f, 340f));
        var box = Img(canvas, "Caixa", sPanel, new Vector2(0.5f, 0.5f), new Vector2(200f, -40f), new Vector2(900f, 380f), true).transform;
        end.statsText = Label(box, "Resumo", "", 46, Plum, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 360f), false);
        Btn(canvas, victory ? "Jogar de novo" : "Tentar de novo", new Vector2(0.5f, 0f), new Vector2(-90f, 150f), new Vector2(540f, 110f), end.PlayAgain);
        Btn(canvas, "Menu", new Vector2(0.5f, 0f), new Vector2(490f, 150f), new Vector2(380f, 110f), end.BackToMenu);
        return SaveScene(scene, name);
    }
}
#endif
