using System;

namespace Novent.Gameplay.Visuals.Art
{
    /// <summary>How a picture must be imported, decided from its manifest row and folder.</summary>
    public static class ArtImportRules
    {
        /// <summary>Pixels per u of world art when the manifest has none (art spec: 216).</summary>
        public const float WorldPixelsPerUnit = 216f;

        // A 128 px icon dropped in the world is then half a unit across.
        public const float IconPixelsPerUnit = 256f;

        public const float UiPixelsPerUnit = 100f;

        public static bool IsCreatureAtlas(string relativePath)
        {
            return relativePath.StartsWith("Creatures/", StringComparison.Ordinal) &&
                (relativePath.EndsWith("_Parts.png", StringComparison.Ordinal) ||
                    relativePath.EndsWith("_Parts_Outline.png", StringComparison.Ordinal));
        }

        /// <summary>Meshes and tiled solids sample these, so they are textures rather than sprites.</summary>
        public static bool IsTexture(ArtRow row)
        {
            return row.Kind == ArtKind.Block || row.Kind == ArtKind.Floor || IsBlockFace(row)
                || row.Path.Contains("/Textures3D/");
        }

        public static bool IsBlockFace(ArtRow row)
        {
            return row.Stem.Contains("_Top") || row.Stem.Contains("_Side_");
        }

        public static bool Repeats(ArtRow row)
        {
            return IsTexture(row) && !row.Stem.Contains("_Decal_") && !row.Path.Contains("/Textures3D/");
        }

        /// <summary>Screen pictures never shrink, so they skip mipmaps.</summary>
        public static bool IsScreenArt(ArtRow row)
        {
            return row.Kind == ArtKind.Ui
                || StartsWith(row, "UI/") || StartsWith(row, "Illustrations/") || StartsWith(row, "Branding/")
                || StartsWith(row, "Items/Icons/") || row.Path.Contains("/Portraits/")
                || (StartsWith(row, "Tools/") && row.Stem.EndsWith("_Icon", StringComparison.Ordinal));
        }

        public static float PixelsPerUnit(ArtRow row)
        {
            if (row.PixelsPerUnit > 0f)
            {
                return row.PixelsPerUnit;
            }
            if (row.Stem.EndsWith("_Icon", StringComparison.Ordinal))
            {
                return IconPixelsPerUnit;
            }
            return IsScreenArt(row) ? UiPixelsPerUnit : WorldPixelsPerUnit;
        }

        private static bool StartsWith(ArtRow row, string prefix)
        {
            return row.Path.StartsWith(prefix, StringComparison.Ordinal);
        }
    }
}
