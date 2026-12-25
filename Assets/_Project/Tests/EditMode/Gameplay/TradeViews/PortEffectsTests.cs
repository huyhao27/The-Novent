using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Trade;
using Novent.Gameplay.TradeViews;
using Novent.Tests.Gameplay.Trade;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TradeViews
{
    public sealed class PortEffectsTests
    {
        private const float RetroSeconds = 0.12f;

        private static readonly Rect s_floor = new(-6.5f, -4f, 13f, 8f);

        [Test]
        public void Watch_WholeVisit_TellsEachMomentOnce()
        {
            var watch = new DockWatch(RetroSeconds);
            var ship = new Ship(1, "TA01") { State = ShipState.Docking };
            Assert.That(watch.Read(ship, 0.05f), Is.EqualTo(DockMoment.None), "first look");

            var puffs = 0;
            for (var time = 0.06f; time < 1.26f; time += 0.01f)
            {
                puffs += watch.Read(ship, time) == DockMoment.Retro ? 1 : 0;
            }
            Assert.That(puffs, Is.EqualTo(10));

            ship.State = ShipState.Waiting;
            Assert.That(watch.Read(ship, 1.3f), Is.EqualTo(DockMoment.Docked));
            Assert.That(watch.Read(ship, 1.5f), Is.EqualTo(DockMoment.None));

            ship.State = ShipState.Served;
            Assert.That(watch.Read(ship, 1.6f), Is.EqualTo(DockMoment.None));

            ship.State = ShipState.Undocking;
            Assert.That(watch.Read(ship, 1.7f), Is.EqualTo(DockMoment.Leaving));
            Assert.That(watch.Read(ship, 1.9f), Is.EqualTo(DockMoment.None));
        }

        [Test]
        public void Watch_NextShipAlreadyThere_IsNoArrival()
        {
            var watch = new DockWatch(RetroSeconds);
            watch.Read(new Ship(1, "TA01") { State = ShipState.Docking }, 0f);
            watch.Read(null, 0.1f);

            Assert.That(watch.Read(new Ship(1, "TA01") { State = ShipState.Waiting }, 0.2f), Is.EqualTo(DockMoment.None));
        }

        [TestCase(DockMoment.None, 0)]
        // Two puffs from each side; reduced motion halves every shower.
        [TestCase(DockMoment.Retro, 2)]
        // Four sparks from each clamp, four puffs of dust and one wave.
        [TestCase(DockMoment.Docked, 13)]
        [TestCase(DockMoment.Leaving, 5)]
        public void Effects_OfEveryMoment_ComeFromTheTable(DockMoment moment, int bits)
        {
            var vfx = new VfxPlayer(new VfxTable(TradeRig.Content.Rows("VfxProfile")), new ShapeBatch(), new ShapeBatch());
            vfx.Step(0f, new Calm());

            DockEffects.Emit(vfx, moment, new Vector2(6.6f, 0f), Vector2.right);

            Assert.That(vfx.AliveCount, Is.EqualTo(bits));
        }

        [Test]
        public void Place_Lamps_StandOnTheTradingFloor()
        {
            var place = PortPlace.Read(TradeRig.Content, s_floor);

            Assert.That(place.Id, Is.EqualTo(PortPlace.Id));
            Assert.That(place.Sources, Has.Count.EqualTo(4));
            foreach (var lamp in place.Sources)
            {
                Assert.That(s_floor.Contains(lamp.Position), $"{lamp.Id} at {lamp.Position}");
                Assert.That(lamp.Radius, Is.GreaterThan(0f));
                // The machine it hangs over is on the left, as in the station.
                Assert.That(!lamp.IsMain || lamp.Position.x < 0f, lamp.Id);
            }
        }

        private sealed class Calm : IViewComfort
        {
            public bool IsMotionReduced => true;

            public bool IsFlickerReduced => false;

            public float Brightness => 1f;

            public float DustShare => 1f;

            public bool HasLights => true;
        }
    }
}
