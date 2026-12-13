using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Tilemaps;
using static SugarRushGirl.EditorTools.EditorUtil;

namespace SugarRushGirl.EditorTools
{
    sealed class GameAssets
    {
        public GameObject Player, Cupcake, Ghost, Star, Gem, Heart, MagicBow, Jelly, MovingPlatform, Checkpoint, Goal;
        public PhysicsMaterial2D NoFriction;
    }

    static class TileNames
    {
        public const string GroundTop = "GroundTop";
        public const string GroundFill = "GroundFill";
        public const string Platform = "CookiePlatform";
        public const string Ladder = "Ladder";
        public const string Spikes = "Spikes";
    }

    static class AssetFactory
    {
        public static string NoFrictionPath => $"{PhysicsFolder}/NoFriction.physicsMaterial2D";
        public static Tile LoadTile(string name) => AssetDatabase.LoadAssetAtPath<Tile>($"{TilesFolder}/{name}.asset");

        static string TilesFolder => $"{GeneratedRoot}/Tiles";
        static string AnimationsFolder => $"{GeneratedRoot}/Animations";
        static string PrefabsFolder => $"{GeneratedRoot}/Prefabs";
        static string PhysicsFolder => $"{GeneratedRoot}/Physics";

        public static GameAssets CreateAll()
        {
            foreach (string folder in new[] { TilesFolder, AnimationsFolder, PrefabsFolder, PhysicsFolder }) EnsureFolder(folder);

            var a = new GameAssets
            {
                NoFriction = Recreate(new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f },
                                      NoFrictionPath),
            };

            CreateTile(TileNames.GroundTop, LoadSprite("Tiles/ground_top"), Tile.ColliderType.Grid);
            CreateTile(TileNames.GroundFill, LoadSprite("Tiles/ground_fill"), Tile.ColliderType.Grid);
            CreateTile(TileNames.Platform, LoadSprite("Tiles/cookie_platform"), Tile.ColliderType.Grid);
            CreateTile(TileNames.Ladder, LoadSprite("Tiles/ladder"), Tile.ColliderType.Grid);
            CreateTile(TileNames.Spikes, LoadSprite("Tiles/spikes"), Tile.ColliderType.Sprite);

            a.Player = CreatePlayer(CreatePlayerAnimator(), a.NoFriction);
            a.Cupcake = CreateCupcake(CreateCupcakeAnimator(), a.NoFriction);
            a.Ghost = CreateGhost(SingleClipController("Ghost", CreateClip("Ghost_Float", Frames("Enemies/ghost_float"), 5, true)));
            a.Star = CreateCollectible("Star", "Star_Spin", CollectibleType.Star, "Collectibles/star_spin", 8);
            a.Gem = CreateCollectible("Gem", "Gem_Shine", CollectibleType.Gem, "Collectibles/gem_shine", 3);
            a.Heart = CreateCollectible("Heart", "Heart_Pulse", CollectibleType.Heart, "Collectibles/heart_pulse", 3);
            a.MagicBow = CreateCollectible("MagicBow", "MagicBow_Glow", CollectibleType.MagicBow, "Collectibles/magicbow", 4);
            a.Jelly = CreateJelly();
            a.MovingPlatform = CreateMovingPlatform();
            a.Checkpoint = CreateCheckpoint();
            a.Goal = CreateGoal();
            AssetDatabase.SaveAssets();
            return a;
        }

        static Tile CreateTile(string name, Sprite sprite, Tile.ColliderType collider)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = collider;
            return Recreate(tile, $"{TilesFolder}/{name}.asset");
        }

        static AnimationClip CreateClip(string name, Sprite[] frames, float fps, bool loop)
        {
            var clip = new AnimationClip { frameRate = Mathf.Max(fps, 1f) };
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = frames
                .Select((sprite, i) => new ObjectReferenceKeyframe { time = i / fps, value = sprite })
                .Append(new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] })
                .ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return Recreate(clip, $"{AnimationsFolder}/{name}.anim");
        }

        static AnimatorController SingleClipController(string name, AnimationClip clip)
        {
            string path = $"{AnimationsFolder}/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            return AnimatorController.CreateAnimatorControllerAtPathWithClip(path, clip);
        }

        static AnimatorStateTransition Instant(AnimatorStateTransition t)
        {
            t.hasExitTime = false;
            t.duration = 0f;
            t.exitTime = 0f;
            return t;
        }

        static AnimatorController CreatePlayerAnimator()
        {
            var idle = CreateClip("Player_Idle", Frames("Player/player_idle"), 4, true);
            var walk = CreateClip("Player_Walk", Frames("Player/player_run"), 8, true);
            var run = CreateClip("Player_Run", Frames("Player/player_run"), 13, true);
            var jump = CreateClip("Player_Jump", Frames("Player/player_jump"), 1, false);
            var fall = CreateClip("Player_Fall", Frames("Player/player_fall"), 1, false);
            var climb = CreateClip("Player_Climb", Frames("Player/player_climb"), 6, true);
            var hurtFrames = Frames("Player/player_hurt");
            var hurt = CreateClip("Player_Hurt", hurtFrames.Concat(hurtFrames).ToArray(), 12, false);

            string path = $"{AnimationsFolder}/Player.controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("VelY", AnimatorControllerParameterType.Float);
            ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Climbing", AnimatorControllerParameterType.Bool);
            ac.AddParameter("ClimbSpeed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

            var sm = ac.layers[0].stateMachine;
            var locomotion = ac.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, 4f);
            tree.AddChild(run, 8f);
            sm.defaultState = locomotion;

            var jumpState = sm.AddState("Jump");
            jumpState.motion = jump;
            var fallState = sm.AddState("Fall");
            fallState.motion = fall;
            var climbState = sm.AddState("Climb");
            climbState.motion = climb;
            climbState.speedParameter = "ClimbSpeed";
            climbState.speedParameterActive = true;
            var hurtState = sm.AddState("Hurt");
            hurtState.motion = hurt;

            var t = Instant(locomotion.AddTransition(jumpState));
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VelY");
            t = Instant(locomotion.AddTransition(fallState));
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            t.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelY");
            Instant(jumpState.AddTransition(fallState)).AddCondition(AnimatorConditionMode.Less, 0f, "VelY");
            Instant(jumpState.AddTransition(locomotion)).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            Instant(fallState.AddTransition(locomotion)).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
            Instant(climbState.AddTransition(locomotion)).AddCondition(AnimatorConditionMode.IfNot, 0, "Climbing");

            var toClimb = Instant(sm.AddAnyStateTransition(climbState));
            toClimb.canTransitionToSelf = false;
            toClimb.AddCondition(AnimatorConditionMode.If, 0, "Climbing");

            var toHurt = Instant(sm.AddAnyStateTransition(hurtState));
            toHurt.canTransitionToSelf = false;
            toHurt.AddCondition(AnimatorConditionMode.If, 0, "Hurt");

            var fromHurt = hurtState.AddTransition(locomotion);
            fromHurt.hasExitTime = true;
            fromHurt.exitTime = 1f;
            fromHurt.duration = 0f;
            return ac;
        }

        static AnimatorController CreateCupcakeAnimator()
        {
            var walk = CreateClip("Cupcake_Walk", Frames("Enemies/cupcake_walk"), 4, true);
            var squash = CreateClip("Cupcake_Squash", new[] { LoadSprite("Enemies/cupcake_squash") }, 1, false);
            var ac = SingleClipController("Cupcake", walk);
            ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            var sm = ac.layers[0].stateMachine;
            var squashState = sm.AddState("Squash");
            squashState.motion = squash;
            var toSquash = Instant(sm.AddAnyStateTransition(squashState));
            toSquash.canTransitionToSelf = false;
            toSquash.AddCondition(AnimatorConditionMode.If, 0, "Die");
            return ac;
        }

        static GameObject SavePrefab(GameObject go)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabsFolder}/{go.name}.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        public static SpriteRenderer AddSprite(GameObject go, Sprite sprite, int order)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        static GameObject CreatePlayer(RuntimeAnimatorController controller, PhysicsMaterial2D material)
        {
            var go = new GameObject("Player") { tag = Tags.Player, layer = ProjectLayers.Player };
            AddSprite(go, Frames("Player/player_idle")[0], 10);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3.2f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.5f, 0.92f);
            col.offset = new Vector2(0f, -0.04f);
            col.sharedMaterial = material;
            go.AddComponent<Animator>().runtimeAnimatorController = controller;

            var groundCheck = new GameObject("GroundCheck").transform;
            groundCheck.SetParent(go.transform, false);
            groundCheck.localPosition = new Vector3(0f, -0.5f, 0f);

            EditorUtil.Set(go.AddComponent<PlayerController>(),
                ("groundCheck", groundCheck),
                ("groundLayers", ProjectLayers.Mask(ProjectLayers.Ground, ProjectLayers.OneWay)),
                ("ladderLayer", ProjectLayers.Mask(ProjectLayers.Ladder)));
            return SavePrefab(go);
        }

        static GameObject CreateCupcake(RuntimeAnimatorController controller, PhysicsMaterial2D material)
        {
            var go = new GameObject("Cupcake") { tag = Tags.Enemy, layer = ProjectLayers.Enemy };
            AddSprite(go, Frames("Enemies/cupcake_walk")[0], 8);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.mass = 5f;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.62f, 0.82f);
            col.offset = new Vector2(0f, -0.09f);
            col.sharedMaterial = material;
            go.AddComponent<Animator>().runtimeAnimatorController = controller;

            EditorUtil.Set(go.AddComponent<EnemyPatrol>(), ("groundLayers", ProjectLayers.Mask(ProjectLayers.Ground, ProjectLayers.OneWay)));
            return SavePrefab(go);
        }

        static GameObject CreateGhost(RuntimeAnimatorController controller)
        {
            var go = new GameObject("Ghost") { tag = Tags.Enemy, layer = ProjectLayers.Enemy };
            AddSprite(go, Frames("Enemies/ghost_float")[0], 9);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.34f;
            col.isTrigger = true;
            go.AddComponent<Animator>().runtimeAnimatorController = controller;
            go.AddComponent<GhostEnemy>();
            return SavePrefab(go);
        }

        static GameObject CreateCollectible(string name, string clipName, CollectibleType type, string framesPath, float fps)
        {
            var frames = Frames(framesPath);
            var go = new GameObject(name);
            AddSprite(go, frames[0], 6);

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.3f;
            col.isTrigger = true;
            go.AddComponent<Animator>().runtimeAnimatorController = SingleClipController(name, CreateClip(clipName, frames, fps, true));
            EditorUtil.Set(go.AddComponent<Collectible>(), ("type", type));
            if (type == CollectibleType.MagicBow) go.transform.localScale = Vector3.one * 1.6f;
            return SavePrefab(go);
        }

        static GameObject CreateJelly()
        {
            var frames = Frames("Props/jelly");
            var go = new GameObject("Jelly") { layer = ProjectLayers.Ground };
            AddSprite(go, frames[0], 5);

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.88f, 0.47f);
            col.offset = new Vector2(0f, -0.26f);
            EditorUtil.Set(go.AddComponent<BouncePad>(), ("idleSprite", frames[0]), ("squashedSprite", frames[1]));
            return SavePrefab(go);
        }

        static GameObject CreateMovingPlatform()
        {
            var go = new GameObject("MarshmallowPlatform") { layer = ProjectLayers.Ground };
            AddSprite(go, LoadSprite("Props/marshmallow_platform"), 4);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            go.AddComponent<BoxCollider2D>().size = new Vector2(3f, 0.5f);
            go.AddComponent<MovingPlatform>();
            return SavePrefab(go);
        }

        static GameObject CreateCheckpoint()
        {
            var frames = Frames("Props/checkpoint");
            var go = new GameObject("Checkpoint");
            AddSprite(go, frames[0], 4);

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, 1f);
            col.isTrigger = true;
            EditorUtil.Set(go.AddComponent<Checkpoint>(), ("inactiveSprite", frames[0]), ("activeSprite", frames[1]));
            return SavePrefab(go);
        }

        static GameObject CreateGoal()
        {
            var go = new GameObject("LollipopGoal");
            AddSprite(go, LoadSprite("Props/lollipop_goal"), 4);

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, 2f);
            col.isTrigger = true;
            go.AddComponent<LevelGoal>();
            return SavePrefab(go);
        }
    }
}
