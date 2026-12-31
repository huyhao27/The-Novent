using Novent.Editor;
using NUnit.Framework;

namespace Novent.Tests.Editor
{
    public sealed class DevScenesBuildFilterTests
    {
        private static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/MainMenu.unity",
            "Assets/_Project/Scenes/Station.unity",
            "Assets/_Project/Scenes/Dev/Flow_Test.unity",
        };

        [Test]
        public void FilterForRelease_ReleaseBuild_DropsDevScenes()
        {
            var kept = DevScenesBuildFilter.FilterForRelease(Scenes, isDevelopment: false);

            Assert.That(kept, Is.EqualTo(new[] { Scenes[0], Scenes[1] }));
        }

        [Test]
        public void FilterForRelease_DevelopmentBuild_KeepsEveryScene()
        {
            var kept = DevScenesBuildFilter.FilterForRelease(Scenes, isDevelopment: true);

            Assert.That(kept, Is.EqualTo(Scenes));
        }
    }
}
