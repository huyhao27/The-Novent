using Novent.Gameplay.TripViews;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay
{
    public sealed class PictureMarkTests
    {
        [Test]
        public void Ring_ShowsTheStateOfTheCatch()
        {
            Assert.That(CaptureRing.KindOf(false, 0.1f), Is.EqualTo(CaptureRing.Kind.Holding));
            Assert.That(CaptureRing.KindOf(true, 0.4f), Is.EqualTo(CaptureRing.Kind.Slipping));
            Assert.That(CaptureRing.KindOf(true, 0.39f), Is.EqualTo(CaptureRing.Kind.Leaving));
        }

        [Test]
        public void Cracks_GrowAtTheStagesOfTheWeb()
        {
            Assert.That(MiningCracks.StageOf(0.04f), Is.EqualTo(0));
            Assert.That(MiningCracks.StageOf(0.05f), Is.EqualTo(1));
            Assert.That(MiningCracks.StageOf(0.4f), Is.EqualTo(2));
            Assert.That(MiningCracks.StageOf(0.75f), Is.EqualTo(3));
        }

        [Test]
        public void Wedge_RunsClockwiseFromTheTopAlongTheEdge()
        {
            Assert.That(Vector2.Distance(PictureMesh.OnEdge(0f), Vector2.up), Is.LessThan(0.001f));
            Assert.That(Vector2.Distance(PictureMesh.OnEdge(0.25f), Vector2.right), Is.LessThan(0.001f));
            Assert.That(Vector2.Distance(PictureMesh.OnEdge(0.375f), new Vector2(1f, -1f)), Is.LessThan(0.001f));
        }
    }
}
