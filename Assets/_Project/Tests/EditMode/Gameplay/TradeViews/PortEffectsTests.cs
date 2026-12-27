using Novent.Gameplay.Shared.Cameras;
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
            Assert.That(place.Sources, Is.Not.Empty);
            foreach (var lamp in place.Sources)
            {
                // The lamp that shows the way out hangs in the doorway.
                Assert.That(s_floor.Contains(lamp.Position) || lamp.Id.EndsWith("-loi-ra"), $"{lamp.Id} at {lamp.Position}");
                Assert.That(lamp.Radius, Is.GreaterThan(0f));
                // The machine it hangs over is on the left, as in the station.
                Assert.That(!lamp.IsMain || lamp.Position.x < 0f, lamp.Id);
            }
        }

        [Test]
        public void TradingLight_DockLamps_BurnOnlyWhileAShipLiesThere()
        {
            var light = TradingLight.Read(TradeRig.Content);
            var docks = new[] { new Dock(0), new Dock(1), new Dock(2) };
            light.Refresh(docks);
            Assert.That(light.Place.Sources, Has.Count.EqualTo(2));

            docks[1].Ship = new Ship(1, "TA01");
            light.Refresh(docks);

            Assert.That(light.Place.Sources, Has.Count.EqualTo(3));
            Assert.That(light.Place.Sources, Has.Some.Matches<LightSourceDef>(lamp => DockLamps.DockOf(lamp.Id) == 1));
        }

        [Test]
        public void DockLamps_OnScreenAtABerth_BelongToThatDockOnly()
        {
            var settings = new PortViewsSettings();
            using var rig = new TradeRig();
            var layout = rig.Trade.Layout;
            for (var i = 0; i < layout.DockCount; i++)
            {
                var berth = IsoView.ToScreen(DockView.BerthOf(layout, i, settings));
                Assert.That(DockLamps.DockAt(berth + new Vector2(0f, 0.8f), layout, settings), Is.EqualTo(i));
            }
            Assert.That(DockLamps.DockAt(IsoView.ToScreen(layout.Fabricator), layout, settings), Is.EqualTo(DockLamps.None));
        }

        [TestCase("kh07-giao-thuong-neo-3", 2)]
        [TestCase("kh07-giao-thuong-quay", DockLamps.None)]
        public void DockLamps_ById_KnowTheirDock(string id, int dock)
        {
            Assert.That(DockLamps.DockOf(id), Is.EqualTo(dock));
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
