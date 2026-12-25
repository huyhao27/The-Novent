using System;
using UnityEditor;
using UnityEngine;

namespace Novent.Editor.Art
{
    /// <summary>Import settings of the pictures of painted places.</summary>
    public sealed class PaintedPlaceImporter : AssetPostprocessor
    {
        public const string Root = "Assets/NoventAssets/Paintings/";

        private const int MaxSize = 8192;

        // Raise to reimport the folder after changing these settings.
        public override uint GetVersion()
        {
            return 1;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.maxTextureSize = MaxSize;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.sRGBTexture = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.isReadable = false;
            // The camera never zooms.
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Compressed;
        }
    }
}
