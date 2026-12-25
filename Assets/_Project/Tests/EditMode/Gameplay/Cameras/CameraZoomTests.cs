using Novent.Gameplay.Cameras;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Cameras
{
    public sealed class CameraZoomTests
    {
        [Test]
        public void MoveTo_WithTime_EasesAndArrives()
        {
            var zoom = new CameraZoom(6.5f);

            zoom.MoveTo(5.1f, 0.9f);
            Assert.That(zoom.Size, Is.EqualTo(6.5f));
            zoom.Step(0.45f);
            Assert.That(zoom.Size, Is.EqualTo(5.8f).Within(1e-3f));
            zoom.Step(1f);

            Assert.That(zoom.Size, Is.EqualTo(5.1f));
        }

        [Test]
        public void MoveTo_WithoutTime_JumpsThere()
        {
            var zoom = new CameraZoom(6.5f);

            zoom.MoveTo(5.1f, 0f);

            Assert.That(zoom.Size, Is.EqualTo(5.1f));
        }
    }
}
