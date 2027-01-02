using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Editor
{
    public class ThirdPartyNoticesTests
    {
        [Test]
        public void SourceFile_ContainsTheRequiredNotices()
        {
            var path = Path.Combine(Application.dataPath, "..", "THIRD-PARTY-NOTICES.txt");

            Assert.That(File.Exists(path), Is.True, path);
            var text = File.ReadAllText(path);
            foreach (var name in new[] { "Montserrat", "Liberation Sans", "glTFast", "Newtonsoft.Json", "WebSocketSharp", "ANTLR" })
            {
                Assert.That(text, Does.Contain(name).IgnoreCase);
            }
        }
    }
}
