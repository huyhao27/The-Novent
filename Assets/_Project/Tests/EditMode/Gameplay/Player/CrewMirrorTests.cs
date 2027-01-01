using Novent.Core.Session;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Player
{
    public sealed class CrewMirrorTests
    {
        private const float Step = 0.02f;

        private readonly FlyerRoster _roster = new();
        private readonly FakeTripMap _map = new() { Current = new MapScene { Id = SceneIds.Belt } };
        private CrewMirror _mirror;

        [SetUp]
        public void SetUp()
        {
            _roster.Clear();
            var me = new RemoteFlyer(new PlayerId(0), 0.5f);
            _roster.SetLocal(me);
            _mirror = new CrewMirror(_roster, new RemoteWalker(new PlayerId(0)), 0.5f, () => new OfflineSession(1),
                () => "Station", () => _map);
        }

        private static CrewSample Flying(ulong player, Vector2 position, string place = SceneIds.Belt)
        {
            return new CrewSample { Player = player, IsFlying = true, Place = place, Position = position, Oxygen = 40f };
        }

        [Test]
        public void Apply_SameSpace_AddsTheFlyerWhereItIs()
        {
            _mirror.Apply(new[] { Flying(7, new Vector2(3f, 4f)) });

            Assert.That(_roster.TryGet(new PlayerId(7), out var flyer), Is.True);
            Assert.That(flyer.Position, Is.EqualTo(new Vector2(3f, 4f)));
            Assert.That(flyer.Oxygen, Is.EqualTo(40f));
        }

        [Test]
        public void Apply_OtherSpaceOrGone_RemovesTheFlyer()
        {
            _mirror.Apply(new[] { Flying(7, Vector2.one) });
            _mirror.Apply(new[] { Flying(7, Vector2.one, SceneIds.Cinder) });
            Assert.That(_roster.All.Count, Is.EqualTo(1));

            _mirror.Apply(new[] { Flying(7, Vector2.one) });
            _mirror.Apply(new CrewSample[0]);
            Assert.That(_roster.All.Count, Is.EqualTo(1));
        }

        [Test]
        public void Apply_AfterTheRosterWasEmptied_AddsAgain()
        {
            _mirror.Apply(new[] { Flying(7, Vector2.one) });
            _roster.Clear();
            _roster.SetLocal(new RemoteFlyer(new PlayerId(0), 0.5f));

            _mirror.Apply(new[] { Flying(7, Vector2.one) });

            Assert.That(_roster.TryGet(new PlayerId(7), out _), Is.True);
        }

        [Test]
        public void Apply_OnFoot_ListsAWalkerNotAFlyer()
        {
            _mirror.Apply(new[] { new CrewSample { Player = 7, Place = "Port", Position = Vector2.one } });

            Assert.That(_mirror.All.Count, Is.EqualTo(1));
            Assert.That(_mirror.All[0].Place, Is.EqualTo("Port"));
            Assert.That(_roster.All.Count, Is.EqualTo(1));
        }

        [Test]
        public void HostTank_SurvivesReconnectAndIgnoresGuestTankNumbers()
        {
            using var rig = new ChapterRig();
            var guest = rig.Session.Join(7, "guest");
            rig.Depart();
            using var mirror = new CrewMirror(_roster, new RemoteWalker(PlayerId.Local), 0.5f,
                () => rig.Session, () => "Station", () => rig.Map, rig.Expedition, () => rig.Equipment, new PlayerNumbers());
            var sample = Flying(guest.Value, Vector2.one);
            sample.TripIndex = rig.Expedition.Current.TripIndex;
            mirror.Apply(new[] { sample });
            Assert.That(_roster.TryGet(guest, out var flyer), Is.True);
            ((IRescueFlyer)flyer).TankOxygen = 50d;

            rig.Session.Leave(guest);
            mirror.Apply(System.Array.Empty<CrewSample>());
            rig.Session.Join(7, "guest");
            sample.Oxygen = sample.MaxOxygen = 1000f;
            mirror.Apply(new[] { sample });

            Assert.That(_roster.TryGet(guest, out var rejoined), Is.True);
            Assert.That(rejoined.Oxygen, Is.EqualTo(50f));
            Assert.That(rejoined.MaxOxygen, Is.EqualTo(rig.Equipment.StatsOf(guest).MaxOxygen));
        }

        [Test]
        public void Track_BetweenSamples_MovesEveryStepAndStopsWhenSilent()
        {
            var track = new RemoteTrack();
            track.Hear(Vector2.zero, Vector2.right * 5f);

            track.Step(Step);
            var first = track.Position.x;
            track.Step(Step);

            Assert.That(first, Is.GreaterThan(0f));
            Assert.That(track.Position.x, Is.GreaterThan(first));
            Assert.That(track.PreviousPosition.x, Is.EqualTo(first));
            for (var i = 0; i < 200; i++)
            {
                track.Step(Step);
            }
            Assert.That(track.Position.x, Is.EqualTo(5f * RemoteTrack.MaxLeadSeconds).Within(0.01f));
        }

        [Test]
        public void Track_FarJump_SnapsInsteadOfSliding()
        {
            var track = new RemoteTrack();
            track.Hear(Vector2.zero, Vector2.zero);

            track.Hear(Vector2.right * 20f, Vector2.zero);

            Assert.That(track.Position, Is.EqualTo(Vector2.right * 20f));
            Assert.That(track.PreviousPosition, Is.EqualTo(Vector2.right * 20f));
        }
    }
}
