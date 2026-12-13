using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SugarRushGirl.EditorTools
{
    public static class GameBuilder
    {
        const string BuildPath = "Build/SugarRushGirl/SugarRushGirl.exe";

        [MenuItem("Sugar Rush/1. Gerar tudo (assets, prefabs e cenas)")]
        public static void BuildAll()
        {
            ConfigureProject();
            ConfigureImporters();
            var assets = AssetFactory.CreateAll();
            SceneFactory.CreateAll(assets);
            AssetDatabase.SaveAssets();
            Debug.Log("[GameBuilder] Project assembled.");
        }

        [MenuItem("Sugar Rush/2. Gerar executável Windows")]
        public static void BuildWindows()
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = Path.GetFullPath(BuildPath),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[GameBuilder] Build: {summary.result}, {summary.totalSize / (1024 * 1024)} MB, errors={summary.totalErrors}");
            if (summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        }

        public static void BuildAllAndExe()
        {
            BuildAll();
            BuildWindows();
        }

        static void ConfigureProject()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            AddTags(tagManager.FindProperty("tags"), Tags.Enemy, Tags.Ladder, Tags.Hazard);

            var layers = tagManager.FindProperty("layers");
            var names = new Dictionary<int, string>
            {
                { ProjectLayers.Ground, Layers.Ground },
                { ProjectLayers.OneWay, Layers.OneWay },
                { ProjectLayers.Ladder, Layers.Ladder },
                { ProjectLayers.Player, Layers.Player },
                { ProjectLayers.Enemy, Layers.Enemy },
                { ProjectLayers.Hazard, Layers.Hazard },
            };
            foreach (var kv in names) layers.GetArrayElementAtIndex(kv.Key).stringValue = kv.Value;
            tagManager.ApplyModifiedPropertiesWithoutUndo();

            PlayerSettings.companyName = "UniFECAF";
            PlayerSettings.productName = "Sugar Rush Girl";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.show = false;
        }

        static void AddTags(SerializedProperty tags, params string[] required)
        {
            foreach (string tag in required)
            {
                bool exists = Enumerable.Range(0, tags.arraySize).Any(i => tags.GetArrayElementAtIndex(i).stringValue == tag);
                if (exists) continue;
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            }
        }

        static void ConfigureImporters()
        {
            AssetDatabase.Refresh();
            var textures = Directory.GetFiles(EditorUtil.ArtRoot, "*.png", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles("Assets/Resources/FX", "*.png"))
                .Select(p => p.Replace('\\', '/'));
            foreach (string path in textures) ConfigureSprite(path);

            foreach (string path in Directory.GetFiles("Assets/Resources/Audio", "*.wav").Select(p => p.Replace('\\', '/')))
                ConfigureAudio(path);
        }

        static void ConfigureSprite(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            bool background = path.Contains("/Background/");
            importer.textureType = TextureImporterType.Sprite;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spritePixelsPerUnit = ProjectLayers.PixelsPerUnit;
            settings.filterMode = FilterMode.Point;
            settings.mipmapEnabled = false;
            settings.alphaIsTransparency = true;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = background ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            settings.wrapMode = background ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            settings.spriteGenerateFallbackPhysicsShape = true;
            importer.SetTextureSettings(settings);

            if (path.Contains("/UI/ui_")) importer.spriteBorder = new Vector4(16, 16, 16, 16);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        static void ConfigureAudio(string path)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            bool music = Path.GetFileName(path).StartsWith("music");
            var settings = importer.defaultSampleSettings;
            settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = music ? 0.6f : 0.8f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }

    static class ProjectLayers
    {
        public const int Ground = 6;
        public const int OneWay = 7;
        public const int Ladder = 8;
        public const int Player = 9;
        public const int Enemy = 10;
        public const int Hazard = 11;
        public const int UI = 5;
        public const int PixelsPerUnit = 32;

        public static LayerMask Mask(params int[] layers) => layers.Aggregate(0, (mask, l) => mask | (1 << l));
    }
}
