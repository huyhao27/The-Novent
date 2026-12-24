using System;
using System.Collections.Generic;
using System.IO;
using Novent.Gameplay.Visuals.Art;

namespace Novent.Editor.Art
{
    /// <summary>The placeholder art on disk and its tables.</summary>
    internal static class PlaceholderArtFolder
    {
        public const string Root = "Assets/_Project/Art/Placeholder/";

        private const string Manifest = "AssetManifest.csv";
        private const string Borders = "UiBorders.csv";

        /// <summary>Read from disk, not through AssetDatabase: it must work while the folder is first imported.</summary>
        public static List<ArtRow> ReadRows()
        {
            var path = Root + Manifest;
            return File.Exists(path) ? ArtManifest.Parse(File.ReadAllText(path)) : new List<ArtRow>();
        }

        public static CsvTable ReadBorders()
        {
            var path = Root + Borders;
            return CsvTable.Parse(File.Exists(path) ? File.ReadAllText(path) : string.Empty);
        }

        public static bool Contains(string assetPath)
        {
            return assetPath.StartsWith(Root, StringComparison.Ordinal);
        }
    }
}
