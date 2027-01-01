using System;
using System.Collections.Generic;
using System.IO;
using Novent.Gameplay.Content;
using Novent.Gameplay.Map.Scenes;
using Novent.Gameplay.Shared.Content;

namespace Novent.Tests.Gameplay.Map
{
    /// <summary>The project's own tables and map files, read once for all map tests.</summary>
    internal static class MapTestContent
    {
        private static readonly Lazy<IContentDatabase> s_database = new(ReadDatabase);
        private static readonly Lazy<MapBuilder> s_builder = new(() => new MapBuilder(Files(), Database));

        public static IContentDatabase Database => s_database.Value;

        public static MapBuilder Builder => s_builder.Value;

        /// <summary>The map files, one of them edited.</summary>
        public static IContentFiles Files(string file = null, Func<string, string> edit = null)
        {
            var maps = new Dictionary<string, string>();
            foreach (string name in new[] { "BeltAndCinder", "BeltShape", "BeltNames", "BeltRegions" })
            {
                string text = GoldenFiles.Content($"Maps/{name}.json");
                maps.Add(name, name == file ? edit(text) : text);
            }

            return new ContentFiles(maps);
        }

        private static IContentDatabase ReadDatabase()
        {
            var tables = new Dictionary<string, string>();
            foreach (string path in Directory.GetFiles(GoldenFiles.ContentFolder("Tables"), "*.csv"))
            {
                tables.Add(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path));
            }

            return new ContentDatabase(tables);
        }
    }
}
