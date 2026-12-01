using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Novent.Editor
{
    /// <summary>
    /// Test scenes stay in Build Settings because networked scene loads need them there, but a release
    /// build must not ship them: their panels can host, join and change the world without the menus.
    /// Only covers builds started from the Build window or a Build Profile; a script calling
    /// BuildPipeline.BuildPlayer directly picks its own scene list.
    /// </summary>
    [InitializeOnLoad]
    public static class DevScenesBuildFilter
    {
        public const string DevScenesFolder = "Assets/_Project/Scenes/Dev/";

        static DevScenesBuildFilter()
        {
            BuildPlayerWindow.RegisterBuildPlayerHandler(Build);
        }

        public static string[] FilterForRelease(string[] scenes, bool isDevelopment)
        {
            if (isDevelopment || scenes == null)
            {
                return scenes;
            }
            return scenes.Where(path => !path.StartsWith(DevScenesFolder, StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        private static void Build(BuildPlayerOptions options)
        {
            var isDevelopment = (options.options & BuildOptions.Development) != 0;
            var kept = FilterForRelease(options.scenes, isDevelopment);
            if (kept.Length != options.scenes.Length)
            {
                Debug.Log($"[Build] Release build: left out {options.scenes.Length - kept.Length} scene(s) under {DevScenesFolder}");
                options.scenes = kept;
            }
            BuildPlayerWindow.DefaultBuildMethods.BuildPlayer(options);
        }
    }
}
