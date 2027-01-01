using System.Linq;
using Novent.UI.Menu.Opening;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public sealed class OpeningFilmMotionTests
    {
        // Recorded from web 164's ve() at a 1774 x 887 viewport. The pod's layer includes its parent transform.
        [TestCase(1, 0.7, 5.5, "FILM_C1_Hand", 1238.8, 376, 1.0244471826)]
        [TestCase(2, 2.5, 5.0, "FILM_C4_Ship", 775, 477.5, 1.02)]
        [TestCase(3, 2.0, 5.5, "FILM_C5_Station", 1160.593947571, 557.138485810, 1.0640420736)]
        [TestCase(4, 2.0, 7.0, "FILM_C4_Wing_Upper", 668.7128, 306.9801, 1.05)]
        [TestCase(5, 2.6, 5.5, "FILM_C5_Station", 1050.186425445, 403.429917438, 1.0630909091)]
        [TestCase(6, 2.0, 6.0, "FILM_C6_Stars", 560, 1330, 1.12)]
        [TestCase(7, 2.0, 4.0, "FILM_C5_Rock_5", -229.2, 1036.3, 2.1239226138)]
        [TestCase(8, 1.6, 4.5, "FILM_C8_Person", 807.700207868, 802, 1.395)]
        public void Sample_AtWebReferenceTime_MatchesLayerAndCamera(
            int scene, double seconds, double duration, string art, double x, double y, double zoom)
        {
            var motion = new OpeningFilmMotion();
            motion.Sample(scene, seconds, false);
            var layer = motion.Layers.First(value => value.Art == art);
            Assert.That(OpeningFilmClock.Duration(scene), Is.EqualTo(duration));
            Assert.That(layer.X, Is.EqualTo(x).Within(0.0001));
            Assert.That(layer.Y, Is.EqualTo(y).Within(0.0001));
            Assert.That(motion.Camera.Zoom, Is.EqualTo(zoom).Within(0.0001));
        }

        [Test]
        public void Sample_ReducedMotion_SuppressesSpinAndKeepsScriptedMovement()
        {
            var motion = new OpeningFilmMotion();
            motion.Sample(5, 2.6, true);
            var station = motion.Layers.First(layer => layer.Art == "FILM_C5_Station");
            Assert.That(station.Turn, Is.Zero);
            Assert.That(station.X, Is.EqualTo(1042.6).Within(0.0001));
            motion.Sample(8, 1.6, true);
            var person = motion.Layers.First(layer => layer.Art == "FILM_C8_Person");
            Assert.That(person.X, Is.EqualTo(806.712641785).Within(0.001));
            Assert.That(person.Y, Is.EqualTo(802));
        }
    }
}
