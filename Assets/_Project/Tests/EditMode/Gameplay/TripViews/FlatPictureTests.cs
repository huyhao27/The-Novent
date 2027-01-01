using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class FlatPictureTests
    {
        [Test]
        public void OnFloor_ShowsWhereTheArtAskedFor()
        {
            var anchor = new Vector2(1.62f, 34.56f);
            var offset = new Vector2(-2f, 1.5f);

            var seen = IsoView.ToScreen(FlatPicture.OnFloor(anchor, offset)) - IsoView.ToScreen(anchor);

            Assert.That(Vector2.Distance(seen, offset), Is.LessThan(0.001f));
        }

        [Test]
        public void Around_AndDoorFrame_CutAsTheWebDoes()
        {
            Assert.That(FlatPicture.Around(108f, 216f, 216f, 324f, 108f), Is.EqualTo(new Rect(-1f, -1f, 2f, 3f)));
            Assert.That(FlatPicture.DoorFrame(5).position, Is.EqualTo(new Vector2(0.25f, 1f / 3f)).Using<Vector2>(
                (a, b) => Vector2.Distance(a, b) < 0.001f ? 0 : 1));
        }
    }
}
