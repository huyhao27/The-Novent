using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Novent.Editor.UI
{
    /// <summary>Where the generated UI lives, and how it is written without losing references or hand edits.</summary>
    internal static class UiAssets
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/UI";
        public const string ConfigFolder = "Assets/_Project/Configs/UI";
        public const string FontSourceFolder = "Assets/_Project/Art/Fonts";
        public const string SpriteFolder = "Assets/_Project/Art/Placeholder/UI";
        public const string BrandingFolder = "Assets/_Project/Art/Placeholder/Branding";

        /// <summary>Label of a generated asset somebody has edited by hand; the builder leaves it alone.</summary>
        public const string KeepLabel = "NoventKeep";

        public static bool IsKept(string path)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            return asset != null && Array.IndexOf(AssetDatabase.GetLabels(asset), KeepLabel) >= 0;
        }

        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                EnsureFolder(Path.GetDirectoryName(path));
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        /// <summary>
        /// Writes the object over the prefab of that name, which keeps its GUID, and removes it from the
        /// scene. A kept prefab is returned as it is on disk.
        /// </summary>
        public static GameObject SavePrefab(GameObject root, string folder, ICollection<string> kept)
        {
            var path = $"{folder}/{root.name}.prefab";
            GameObject prefab;
            if (IsKept(path))
            {
                kept.Add(path);
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            else
            {
                EnsureFolder(folder);
                RecordNestedChanges(root);
                prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out var isSaved);
                if (!isSaved)
                {
                    throw new IOException($"Could not write {path}.");
                }
            }
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            var parent = Path.GetDirectoryName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent.Replace('\\', '/'), Path.GetFileName(path));
        }

        // Values set straight on a nested prefab's components only survive as overrides when recorded.
        private static void RecordNestedChanges(GameObject root)
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (!PrefabUtility.IsPartOfPrefabInstance(transform))
                {
                    continue;
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(transform.gameObject);
                foreach (var component in transform.GetComponents<Component>())
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                }
            }
        }
    }
}
