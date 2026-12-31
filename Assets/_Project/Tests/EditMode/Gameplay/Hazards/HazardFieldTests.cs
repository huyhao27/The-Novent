using System.Collections.Generic;
using Novent.Gameplay.Hazards;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Hazards
{
    public sealed class HazardFieldTests
    {
        private const float Close = 0.001f;
        private const float Step = 0.02f;

        private HazardField _field;
        private TargetFlyer _flyer;

        [SetUp]
        public void SetUp()
        {
            _flyer = new TargetFlyer { Position = new Vector2(500f, 500f) };
            _field = new HazardField(TestHazards.All, Step, () => new SoloFlyers { Local = _flyer });
        }

        [Test]
        public void Step_Debris_MovesAlongItsPathAndJumpsBackWithoutBlending()
        {
            Begin(Debris());
            var debris = _field.Active[0];

            Run(100);
            Assert.That(debris.Position.x, Is.EqualTo(6f).Within(Close));
            Assert.That(debris.PreviousPosition.x, Is.EqualTo(5.96f).Within(Close));
            Run(800);

            Assert.That(debris.Position.x, Is.EqualTo(2f).Within(Close));
            Assert.That(debris.PreviousPosition, Is.EqualTo(debris.Position));
        }

        [Test]
        public void Step_DebrisTouchesThePlayer_PushesAwayFromItsCentre()
        {
            Begin(Debris());
            _flyer.Position = new Vector2(10f, 6f);

            Run(400);

            Assert.That(_flyer.Hits, Has.Count.EqualTo(1), "the debris needs less than the hit interval to pass");
            var hit = _flyer.Hits[0];
            Assert.That(hit.IsHazard, Is.True);
            Assert.That(hit.OxygenDamage, Is.EqualTo(8f));
            Assert.That(hit.PushVelocity.magnitude, Is.EqualTo(4f).Within(Close));
            Assert.That(hit.PushVelocity.x, Is.Positive, "still ahead of the debris");
            Assert.That(hit.PushVelocity.y, Is.Positive);
        }

        [Test]
        public void Step_StayingWithTheDebris_HitsEveryTwoSeconds()
        {
            Begin(Debris());

            for (var i = 0; i < 201; i++)
            {
                _flyer.Position = _field.Active[0].Position;
                Run(1);
            }

            Assert.That(_flyer.Hits, Has.Count.EqualTo(3));
        }

        [Test]
        public void Step_CableOverThePlayer_HitsOncePerDischarge()
        {
            Begin(new HazardSite("c", "H02", new Vector2(42f, 10f), new Vector2(46f, 10f), 0f));
            _flyer.Position = new Vector2(44f, 10.6f);

            Run(174);
            Assert.That(_flyer.Hits, Is.Empty, "3.5 s of rest first");
            Run(1);
            Assert.That(_flyer.Hits, Has.Count.EqualTo(1));
            Run(249);
            Assert.That(_flyer.Hits, Has.Count.EqualTo(1));
            Run(1);

            Assert.That(_flyer.Hits, Has.Count.EqualTo(2));
            Assert.That(_flyer.Hits[1].StunSeconds, Is.EqualTo(0.5f));
            Assert.That(_flyer.Hits[1].PushVelocity, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Step_CinderCablesLoseBossPower_BothRestUntilResetAndStayOffAfterDefeat()
        {
            var fighting = true;
            var defeated = false;
            _field = new HazardField(TestHazards.All, Step, () => new SoloFlyers { Local = _flyer }, () => fighting || defeated);
            var cable = new HazardSite("CINDER:H02", "H02", new Vector2(42f, 10f), new Vector2(46f, 10f), 0f);
            var other = new HazardSite("CINDER:H02-2", "H02", new Vector2(50f, 2f), new Vector2(54f, 2f), 2.5f);
            _field.BeginTrip(new TripContext(1, 1u, DayPhase.Morning));
            _field.EnterScene(new MapScene { Id = SceneIds.Cinder, Hazards = new[] { cable, other } });
            _flyer.Position = new Vector2(44f, 10f);
            Run(175);

            Assert.That(_field.Active[0].Phase, Is.EqualTo(HazardPhase.Resting));
            Assert.That(_field.Active[0].IsPowered || _field.Active[1].IsPowered, Is.False);
            Assert.That(_flyer.Hits, Is.Empty);

            fighting = false;
            Run(1);
            Assert.That(_field.Active[0].IsPowered && _field.Active[1].IsPowered, Is.True);
            Assert.That(_flyer.Hits, Has.Count.EqualTo(1));

            defeated = true;
            Run(250);
            Assert.That(_field.Active[0].IsPowered || _field.Active[1].IsPowered, Is.False);
            Assert.That(_flyer.Hits, Has.Count.EqualTo(1));

            _field.EnterScene(new MapScene { Id = SceneIds.Belt, Hazards = new[] { cable } });
            Assert.That(_field.Active[0].IsPowered, Is.True);
        }

        [Test]
        public void Step_PlayerInvulnerable_HitsAsSoonAsThatEnds()
        {
            Begin(new HazardSite("c", "H02", new Vector2(42f, 10f), new Vector2(46f, 10f), 0f));
            _flyer.Position = new Vector2(44f, 10f);
            _flyer.IsInvulnerable = true;
            Run(180);
            Assert.That(_flyer.Hits, Is.Empty);

            _flyer.IsInvulnerable = false;
            Run(1);

            Assert.That(_flyer.Hits, Has.Count.EqualTo(1));
        }

        [Test]
        public void FlowAt_VentBlowing_PushesFromStartToEndWithoutHitting()
        {
            Begin(new HazardSite("v", "H03", new Vector2(0f, 0f), new Vector2(0f, 12f), 0f));
            _flyer.Position = new Vector2(1.8f, 6f);
            Run(149);
            Assert.That(_field.FlowAt(_flyer.Position, 0.4f), Is.EqualTo(Vector2.zero), "still warning");

            Run(1);

            Assert.That(_field.FlowAt(_flyer.Position, 0.4f), Is.EqualTo(new Vector2(0f, 3.2f)));
            Assert.That(_field.FlowAt(new Vector2(2f, 6f), 0.4f), Is.EqualTo(Vector2.zero));
            Assert.That(_flyer.Hits, Is.Empty);
        }

        [Test]
        public void DistanceTo_Strip_IsNegativeInsideAndMeasuredToTheCornerOutside()
        {
            Begin(new HazardSite("v", "H03", new Vector2(2f, 5f), new Vector2(38f, 5f), 0f));
            var vent = _field.Active[0];

            Assert.That(vent.DistanceTo(new Vector2(0f, 8f)), Is.EqualTo(2.5f).Within(Close));
            Assert.That(vent.DistanceTo(new Vector2(10f, 5.5f)), Is.EqualTo(-1f).Within(Close));
            Assert.That(vent.DistanceTo(new Vector2(20f, 9f)), Is.EqualTo(2.5f).Within(Close));
        }

        [Test]
        public void EnterScene_MidTrip_KeepsTheClockRunning()
        {
            Begin(Debris());
            Run(100);
            _field.EnterScene(new MapScene { Id = SceneIds.Cinder });
            Assert.That(_field.Active, Is.Empty);
            Run(50);

            _field.EnterScene(new MapScene { Id = SceneIds.Belt, Hazards = new[] { Debris() } });

            Assert.That(_field.Active[0].Position.x, Is.EqualTo(8f).Within(Close));
        }

        [Test]
        public void EndTrip_ClearsAndNextTripStartsTheClockAgain()
        {
            Begin(Debris());
            Run(100);
            _field.EndTrip();
            Assert.That(_field.IsRunning, Is.False);
            Assert.That(_field.Active, Is.Empty);

            Begin(Debris());

            Assert.That(_field.Active[0].Position.x, Is.EqualTo(2f).Within(Close));
        }

        [Test]
        public void EnterScene_UnknownProfile_ThrowsItsId()
        {
            Assert.That(
                () => Begin(new HazardSite("x", "H99", Vector2.zero, Vector2.one, 0f)),
                Throws.TypeOf<KeyNotFoundException>().With.Message.Contains("H99"));
        }

        private static HazardSite Debris()
        {
            return new HazardSite("d", "H01", new Vector2(2f, 5f), new Vector2(38f, 5f), 0f);
        }

        private void Begin(params HazardSite[] sites)
        {
            _field.BeginTrip(new TripContext(1, 1u, DayPhase.Morning));
            _field.EnterScene(new MapScene { Id = SceneIds.Belt, Hazards = sites });
        }

        private void Run(int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                _field.Step(Step);
            }
        }
    }
}
