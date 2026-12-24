using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using UnityEngine;

namespace Novent.Gameplay.Content
{
    /// <summary>Registers IContentDatabase, IGameText and IContentFiles.</summary>
    [Serializable]
    public sealed class ContentModule : IGameModule
    {
        [SerializeField] private ContentLibrary _library;

        public IReadOnlyList<Type> RequiredServices => Array.Empty<Type>();

        public void Install()
        {
            var library = _library;
#if !UNITY_EDITOR
            library = library != null ? library : Resources.Load<ContentLibrary>(ContentLibrary.ResourcesPath);
#endif
            if (library != null)
            {
                Register(library.Tables(), library.Maps(), library.Texts());
                return;
            }
#if UNITY_EDITOR
            // Straight from the folder, so an edited or new table counts on the next Play; the library
            // asset is only refilled for builds.
            Register(ReadFolder("Tables", "*.csv"), ReadFolder("Maps", "*.json"), ReadFolder("Text", "*.csv"));
#else
            throw new InvalidOperationException(
                $"No ContentLibrary: assign one in the ModuleCatalog or put it at Resources/{ContentLibrary.ResourcesPath}.");
#endif
        }

        public void Uninstall()
        {
            Services.Unregister<IContentDatabase>();
            Services.Unregister<IGameText>();
            Services.Unregister<IContentFiles>();
        }

        private static void Register(
            IReadOnlyDictionary<string, string> tables,
            IReadOnlyDictionary<string, string> maps,
            IReadOnlyDictionary<string, string> texts)
        {
            Services.Register<IContentDatabase>(new ContentDatabase(tables));
            Services.Register<IGameText>(new GameText(texts));
            Services.Register<IContentFiles>(new ContentFiles(maps));
        }

#if UNITY_EDITOR
        private static Dictionary<string, string> ReadFolder(string folder, string pattern)
        {
            var files = new Dictionary<string, string>();
            var root = System.IO.Path.Combine(Application.dataPath, "_Project", "Content", folder);
            foreach (var path in System.IO.Directory.GetFiles(root, pattern))
            {
                files.Add(System.IO.Path.GetFileNameWithoutExtension(path), System.IO.File.ReadAllText(path));
            }
            return files;
        }
#endif
    }
}
