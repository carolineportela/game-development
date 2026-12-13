using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SugarRushGirl.EditorTools
{
    static class EditorUtil
    {
        public const string ArtRoot = "Assets/Art";
        public const string GeneratedRoot = "Assets/Generated";

        public static void Set(Object target, params (string field, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p == null) throw new ArgumentException($"{target.GetType().Name} has no serialized field '{field}'");
                Assign(p, value);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Assign(SerializedProperty p, object value)
        {
            switch (value)
            {
                case Object o: p.objectReferenceValue = o; break;
                case Enum e: p.enumValueIndex = Convert.ToInt32(e); break;
                case LayerMask m: p.intValue = m.value; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case bool b: p.boolValue = b; break;
                case string s: p.stringValue = s; break;
                case Vector2 v2: p.vector2Value = v2; break;
                case Vector3 v3: p.vector3Value = v3; break;
                default: throw new ArgumentException($"Unsupported value type {value?.GetType().Name}");
            }
        }

        public static Sprite LoadSprite(string relativePath)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/{relativePath}.png");
            if (sprite == null) Debug.LogError($"Sprite not found: {relativePath}");
            return sprite;
        }

        public static Sprite[] Frames(string relativePath)
        {
            var frames = new List<Sprite>();
            for (int i = 0; ; i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/{relativePath}_{i}.png");
                if (sprite == null) break;
                frames.Add(sprite);
            }
            if (frames.Count == 0) Debug.LogError($"Frames not found: {relativePath}");
            return frames.ToArray();
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static T Recreate<T>(T asset, string path) where T : Object
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
