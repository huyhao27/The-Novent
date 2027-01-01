using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.TripViews;
using NUnit.Framework;
using UnityEngine;
using FakeCreature = Novent.Tests.Gameplay.Audio.FakeCreature;
using FakeFlyer = Novent.Tests.Gameplay.Creatures.FakeFlyer;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class TripCameraFilmTests
    {
        [Test]
        public void IsQuiet_OnlyLivingPursuitInRangeDelaysTheVisit()
        {
            var creature = new FakeCreature { Mood = CreatureMood.Chasing, Position = Vector2.right * 8f };
            var active = new[] { creature };

            Assert.That(TripCameraFilm.IsQuiet(Vector2.zero, active, 8f), Is.False);
            creature.Position += Vector2.right * 0.01f;
            Assert.That(TripCameraFilm.IsQuiet(Vector2.zero, active, 8f), Is.True);
            creature.Position = Vector2.right;
            creature.Hp = 0f;
            Assert.That(TripCameraFilm.IsQuiet(Vector2.zero, active, 8f), Is.True);
        }

        [TestCase(true, false, 51f, true)]
        [TestCase(true, false, 50f, false)]
        [TestCase(true, true, 100f, false)]
        [TestCase(false, false, 100f, false)]
        public void CanWatch_UsesLocalStatusMotionSettingAndOxy(bool outside, bool reduceMotion, float oxygen, bool allowed)
        {
            Assert.That(TripCameraFilm.CanWatch(outside, reduceMotion, oxygen, 100f, 0.5f), Is.EqualTo(allowed));
        }

        [Test]
        public void IsLocalFlyer_CrewHitOnlyInterruptsItsOwnViewAndSpectatorsHaveNoFlyer()
        {
            var host = new FakeFlyer(1, Vector2.zero);
            var guest = new FakeFlyer(2, Vector2.right);

            Assert.That(TripCameraFilm.IsLocalFlyer(host, guest.Owner), Is.False);
            Assert.That(TripCameraFilm.IsLocalFlyer(guest, guest.Owner), Is.True);
            Assert.That(TripCameraFilm.IsLocalFlyer(null, guest.Owner), Is.False);
        }

        [Test]
        public void NearestPoint_LongWreckUsesThePathInsteadOfItsCenter()
        {
            var mark = new MapMark("wreck", "Landmark", new Vector2(20f, 1f), Vector2.zero, 0f, 0f,
                pathStart: new Vector2(0f, 1f), pathEnd: new Vector2(40f, 1f));

            Assert.That(TripCameraFilm.NearestPoint(mark, new Vector2(4f, 10f)), Is.EqualTo(new Vector2(4f, 1f)));
        }
    }
}
