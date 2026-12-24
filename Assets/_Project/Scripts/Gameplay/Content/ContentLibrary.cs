using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Content
{
    /// <summary>
    /// The content files a build ships with. In the Editor the context menu fills it from
    /// Assets/_Project/Content.
    /// </summary>
    [CreateAssetMenu(menuName = "Novent/Content Library", fileName = "ContentLibrary")]
    public sealed class ContentLibrary : ScriptableObject
    {
        public const string ResourcesPath = "ContentLibrary";

        [SerializeField] private List<TextAsset> _tables = new();
        [SerializeField] private List<TextAsset> _maps = new();
        [SerializeField] private List<TextAsset> _texts = new();

        public Dictionary<string, string> Tables() => Read(_tables);

        public Dictionary<string, string> Maps() => Read(_maps);

        public Dictionary<string, string> Texts() => Read(_texts);

        private Dictionary<string, string> Read(List<TextAsset> assets)
        {
            var files = new Dictionary<string, string>(assets.Count);
            foreach (var asset in assets)
            {
                if (asset == null)
                {
                    Debug.LogError($"{name} has an empty slot; refill it from the context menu.", this);
                    continue;
                }
                files.Add(asset.name, asset.text);
            }
            return files;
        }

#if UNITY_EDITOR
        private const string Root = "Assets/_Project/Content/";

        [ContextMenu("Fill From Content Folder")]
        private void FillFromContentFolder()
        {
            Fill(_tables, "Tables", "*.csv");
            Fill(_maps, "Maps", "*.json");
            Fill(_texts, "Text", "*.csv");
            UnityEditor.EditorUtility.SetDirty(this);
        }

        private static void Fill(List<TextAsset> target, string folder, string pattern)
        {
            target.Clear();
            foreach (var path in System.IO.Directory.GetFiles(Root + folder, pattern))
            {
                target.Add(UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(path.Replace('\\', '/')));
            }
        }

        // A build must never ship with yesterday's tables because nobody opened the context menu.
        private sealed class BuildFill : UnityEditor.Build.IPreprocessBuildWithReport
        {
            public int callbackOrder => 0;

            public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
            {
                var library = Resources.Load<ContentLibrary>(ResourcesPath);
                if (library != null)
                {
                    library.FillFromContentFolder();
                    UnityEditor.AssetDatabase.SaveAssetIfDirty(library);
                }
            }
        }
#endif
    }
}
