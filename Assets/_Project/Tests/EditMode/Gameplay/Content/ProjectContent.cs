using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;

namespace Novent.Tests.Gameplay.Content
{
    /// <summary>The shipped content files, read from disk relative to this source file.</summary>
    public static class ProjectContent
    {
        public static Dictionary<string, string> Read(string folder, string pattern, [CallerFilePath] string source = "")
        {
            var project = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source), "..", "..", "..", ".."));
            var files = new Dictionary<string, string>();
            foreach (var path in Directory.GetFiles(Path.Combine(project, "Content", folder), pattern))
            {
                files.Add(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path));
            }
            return files;
        }
    }
}
