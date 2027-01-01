using System;
using System.Globalization;
using Novent.Gameplay.Visuals.Art;
using UnityEditor;
using UnityEngine;

namespace Novent.Editor.Art
{
    /// <summary>
    /// Imports everything under Art/Placeholder from the manifest, so replacing a file or a manifest
    /// line is all an art swap needs.
    /// </summary>
    public sealed class PlaceholderArtImporter : AssetPostprocessor
    {
        private const int MaxSize = 2048;

        // Sheets hold many frames; scaling one down blurs every frame and breaks its cell size.
        private const int MaxSheetSize = 4096;
        private const string SheetSuffix = "_Sheet";
        private const float AlphaCutoff = 0.5f;

        // Raise to reimport the folder after changing these settings.
        public override uint GetVersion()
        {
            return 1;
        }

        private void OnPreprocessTexture()
        {
            if (!PlaceholderArtFolder.Contains(assetPath))
            {
                return;
            }
            context.DependsOnSourceAsset(PlaceholderArtFolder.Root + "AssetManifest.csv");
            var relative = assetPath.Substring(PlaceholderArtFolder.Root.Length);
            var importer = (TextureImporter)assetImporter;
            // Parts use pixel-space atlas crops from the rig rather than sprite import geometry.
            if (ArtImportRules.IsCreatureAtlas(relative))
            {
                importer.textureType = TextureImporterType.Default;
                importer.maxTextureSize = MaxSize;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.sRGBTexture = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            var row = Find(relative);
            if (row == null)
            {
                Debug.LogWarning($"{relative} has no line in AssetManifest.csv; default import settings kept.");
                return;
            }

            // Opening film placements are in the original art pixels, including the 2400 px star field.
            var needsOriginalSize = row.Path.StartsWith("Illustrations/Opening/", StringComparison.Ordinal);
            importer.maxTextureSize = needsOriginalSize || row.Stem.EndsWith(SheetSuffix, StringComparison.Ordinal) ? MaxSheetSize : MaxSize;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;

            if (ArtImportRules.IsTexture(row))
            {
                ImportAsTexture(importer, row);
            }
            else
            {
                ImportAsSprite(importer, row, relative);
            }
        }

        private static void ImportAsTexture(TextureImporter importer, ArtRow row)
        {
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = ArtImportRules.Repeats(row) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        }

        private void ImportAsSprite(TextureImporter importer, ArtRow row, string relative)
        {
            var isScreenArt = ArtImportRules.IsScreenArt(row);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = !isScreenArt;
            // Without this, thin parts fade out of cut-out sprites in the smaller mip levels.
            importer.mipMapsPreserveCoverage = !isScreenArt;
            importer.alphaTestReferenceValue = AlphaCutoff;
            if (row.Kind == ArtKind.Ui)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            // A tight mesh would crop the rect that BillboardSprite builds its quad from.
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = row.HasPivot ? row.Pivot : new Vector2(0.5f, 0.5f);
            settings.spritePixelsPerUnit = ArtImportRules.PixelsPerUnit(row);
            settings.spriteBorder = Border(relative);
            importer.SetTextureSettings(settings);
        }

        private static ArtRow Find(string relative)
        {
            foreach (var row in PlaceholderArtFolder.ReadRows())
            {
                if (row.Path == relative)
                {
                    return row;
                }
            }
            return null;
        }

        private Vector4 Border(string relative)
        {
            context.DependsOnSourceAsset(PlaceholderArtFolder.Root + "UiBorders.csv");
            var table = PlaceholderArtFolder.ReadBorders();
            for (var i = 0; i < table.Count; i++)
            {
                if (table.Get(i, "File") == relative)
                {
                    return new Vector4(Value(table, i, "Left"), Value(table, i, "Bottom"),
                        Value(table, i, "Right"), Value(table, i, "Top"));
                }
            }
            return Vector4.zero;
        }

        private static float Value(CsvTable table, int row, string column)
        {
            return float.Parse(table.Get(row, column), CultureInfo.InvariantCulture);
        }

        [MenuItem("Novent/Art/Reimport Placeholder Art")]
        public static void ReimportAll()
        {
            AssetDatabase.ImportAsset(PlaceholderArtFolder.Root.TrimEnd('/'),
                ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }
    }
}
