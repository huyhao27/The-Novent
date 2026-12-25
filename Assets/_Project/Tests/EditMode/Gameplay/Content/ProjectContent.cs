using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;

namespace Novent.Tests.Gameplay.Content
{
    /// <summary>The shipped content files, found from the folder of the calling test upwards.</summary>
    public static class ProjectContent
    {
        public static Dictionary<string, string> Read(string folder, string pattern, [CallerFilePath] string source = "")
        {
            var files = new Dictionary<string, string>();
            foreach (var path in Directory.GetFiles(FolderAbove(source, Path.Combine("Content", folder)), pattern))
            {
                files.Add(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path));
            }
            return files;
        }

        private static string FolderAbove(string source, string name)
        {
            for (var place = Directory.GetParent(source); place != null; place = place.Parent)
            {
                // Tests/EditMode/Gameplay/Content holds tests, not data; the asked subfolder tells them apart.
                var folder = Path.Combine(place.FullName, name);
                if (Directory.Exists(folder))
                {
                    return folder;
                }
            }
            throw new DirectoryNotFoundException($"No {name} above {source}");
        }
    }
}
