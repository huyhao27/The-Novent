using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Novent.Editor.UI
{
    /// <summary>
    /// Makes TextMeshPro font assets from the Montserrat files. They are dynamic: a glyph enters the atlas
    /// when a text first needs it, so every Vietnamese letter works without a character list.
    /// </summary>
    internal static class UiFontBuilder
    {
        private const int SamplingSize = 72;
        private const int Padding = 7;
        private const int AtlasSize = 1024;
        private const string EssentialsPackage = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        /// <summary>TextMeshPro's shaders and settings live in the project, not in the package.</summary>
        public static bool HasEssentials => Shader.Find("TextMeshPro/Mobile/Distance Field") != null
            && Resources.Load<TMP_Settings>("TMP Settings") != null;

        public static void ImportEssentials()
        {
            AssetDatabase.ImportPackage(Path.GetFullPath(EssentialsPackage), false);
        }

        public static TMP_FontAsset Build(string weight)
        {
            var path = $"{UiAssets.ConfigFolder}/Fonts/Montserrat-{weight} SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null)
            {
                return existing;
            }
            var sourcePath = $"{UiAssets.FontSourceFolder}/Montserrat-{weight}.ttf";
            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null)
            {
                throw new FileNotFoundException("The UI font is missing.", sourcePath);
            }
            var font = TMP_FontAsset.CreateFontAsset(
                source, SamplingSize, Padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, true);
            if (font == null)
            {
                throw new IOException($"TextMeshPro could not read {sourcePath}. Its importer needs Include Font Data.");
            }
            UiAssets.EnsureFolder(Path.GetDirectoryName(path));
            font.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(font, path);
            // The atlas and material exist in memory only until they are stored inside the font asset.
            font.atlasTexture.name = font.name + " Atlas";
            font.material.name = font.name + " Material";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
            return font;
        }
    }
}
