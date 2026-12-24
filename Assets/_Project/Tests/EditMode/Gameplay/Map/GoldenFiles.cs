using System.IO;
using System.Runtime.CompilerServices;
using Newtonsoft.Json.Linq;

namespace Novent.Tests.Gameplay.Map
{
    /// <summary>Reads recorded results and project content by path, so these tests also run outside the Editor.</summary>
    internal static class GoldenFiles
    {
        public static JObject Read(string name)
        {
            return JObject.Parse(File.ReadAllText(Path.Combine(TestFolder(), "Golden", name)));
        }

        public static string Content(string relativePath)
        {
            return File.ReadAllText(ContentFolder(relativePath));
        }

        public static string ContentFolder(string relativePath)
        {
            return Path.Combine(TestFolder(), "../../../../Content", relativePath);
        }

        private static string TestFolder([CallerFilePath] string path = null)
        {
            return Path.GetDirectoryName(path);
        }
    }
}
