using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Player
{
    public sealed class TripPlayerTests
    {
        private const float Close = 0.001f;
        private const string Gun = "TOL-602";

        private PlayerRig _rig;
        private TripPlayer _trip;
        private MapScene _belt;

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAll();
            _rig = new PlayerRig();
            _belt = new MapScene
            {
                Id = SceneIds.Belt, Geometry = PlayerRig.Space(), Spawn = new Vector2(3f, 48f), SpawnFacingDegrees = 90f
            };
            _rig.Map.Current = _belt;
            _trip = new TripPlayer(
                _rig.Roster, _rig.Pods, _rig.Numbers, new PlayerSettings(), new RecoilTable(), _rig.Commands,
                _rig.Interactions, () => new OfflineSession(1),
                new TripServices
                {
                    Map = () => _rig.Map,
                    Hazards = () => _rig.Hazards,
                    Equipment = () => new FakeEquipment { Stats = _rig.Stats },
                    Story = () => new FakeStory()
                });
        }

        [TearDown]
        public void TearDown()
        {
            _trip.Dispose();
            _rig.Pods.Dispose();
            EventBusRegistry.ClearAll();
        }

        [Test]
        public void Trip_BeginAndEnd_OwnTheLocalFlyerAndTheInteractions()
        {
            Assert.That(_trip.IsRunning, Is.False);

            Begin();
            Assert.That(_rig.Roster.Local.Position, Is.EqualTo(_belt.Spawn));
            Assert.That(_rig.Roster.Local.Facing.y, Is.EqualTo(1f).Within(Close));
            Assert.That(_rig.Interactions.Actor, Is.SameAs(_rig.Roster.Local));
            _trip.EndTrip();

            Assert.That(_trip.IsRunning, Is.False);
            Assert.That(_rig.Roster.Local, Is.Null);
            Assert.That(_rig.Roster.All, Is.Empty);
            Assert.That(_rig.Interactions.Actor, Is.Null);
        }

        [Test]
        public void Step_OxygenEventEndsTheTrip_FinishesTheStep()
        {
            _rig.Stats.MaxOxygen = 0.02f;
            Begin();
            EventBus<OxygenDepletedEvent>.Subscribe(_ => _trip.EndTrip());

            _trip.Step(PlayerRig.Step);
            _trip.Step(PlayerRig.Step);

            Assert.That(_trip.IsRunning, Is.False);
        }

        [Test]
        public void ToolFired_KnownRecoil_PushesTheShooterBack()
        {
            Begin();

            Fire(Vector2.right);
            Run(40);

            Assert.That(_rig.Roster.Local.Position.x - _belt.Spawn.x, Is.EqualTo(-0.28167f).Within(Close));
        }

        [Test]
        public void ToolFired_WhileSteering_PushesHalfAsHard()
        {
            Begin();
            _rig.Commands.Current = new PlayerCommand { Move = new Vector2(0f, 0.0001f) };

            Fire(Vector2.right);
            _trip.Step(PlayerRig.Step);

            Assert.That(_rig.Roster.Local.Velocity.x, Is.EqualTo(-1.3f + 18f * PlayerRig.Step).Within(0.01f));
        }

        [Test]
        public void ToolFired_BackingIntoAHazard_DoesNotPush()
        {
            Begin();
            var below = new FakeStrip(_belt.Spawn.y - 0.9f);
            _rig.Hazards.Hazards.Add(below);

            Fire(Vector2.up);
            Run(5);
            Assert.That(_rig.Roster.Local.Position, Is.EqualTo(_belt.Spawn));
            Fire(Vector2.down);
            Run(40);

            Assert.That(_rig.Roster.Local.Position.y, Is.GreaterThan(_belt.Spawn.y + 0.2f), "away from it is fine");
        }

        [Test]
        public void ToolFired_BySomeoneElse_IsIgnored()
        {
            Begin();

            EventBus<ToolFiredEvent>.Publish(new ToolFiredEvent(new PlayerId(9), Gun, Vector2.zero, Vector2.right, null));
            Run(5);

            Assert.That(_rig.Roster.Local.Position, Is.EqualTo(_belt.Spawn));
        }

        [Test]
        public void CacheUsed_ByTheLocalPlayer_RefillsWithoutTheBottleCap()
        {
            Begin();
            Run(5000);

            EventBus<CacheUsedEvent>.Publish(new CacheUsedEvent(PlayerRig.Me, "c", 60f));
            EventBus<CacheUsedEvent>.Publish(new CacheUsedEvent(new PlayerId(9), "c", 60f));

            Assert.That(_rig.Roster.Local.Oxygen, Is.EqualTo(290f).Within(Close));
            Assert.That(_rig.Roster.Local.BottleRestoreLeft, Is.EqualTo(82.5f).Within(Close));
        }

        [Test]
        public void DevCheat_Teleport_MovesTheFlyerOnThePlane()
        {
            Begin();

            EventBus<DevCheatEvent>.Publish(new DevCheatEvent(
                PlayerRig.Me, new DevCheatRequest { Cheat = DevCheat.Teleport, Position = new Vector3(10f, 2f, 20f) }));

            Assert.That(_rig.Roster.Local.Position, Is.EqualTo(new Vector2(10f, 20f)));
        }

        [Test]
        public void Roster_RemoteFlyers_JoinAllButCannotReplaceTheLocalOne()
        {
            Begin();
            var mate = new FakeFlyer(new PlayerId(9));

            _rig.Roster.AddRemote(mate);
            _rig.Roster.AddRemote(new FakeFlyer(new PlayerId(9)));

            Assert.That(_rig.Roster.All, Has.Count.EqualTo(2));
            Assert.That(() => _rig.Roster.AddRemote(new FakeFlyer(PlayerRig.Me)), Throws.ArgumentException);
            _rig.Roster.RemoveRemote(PlayerRig.Me);
            Assert.That(_rig.Roster.Local, Is.Not.Null);
            Assert.That(_rig.Roster.TryGet(PlayerRig.Me, out _), Is.True);
        }

        private void Begin()
        {
            _trip.BeginTrip(new TripContext(1, 1u, DayPhase.Morning));
            _trip.EnterScene(_belt);
        }

        private void Run(int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                _trip.Step(PlayerRig.Step);
            }
        }

        private static void Fire(Vector2 direction)
        {
            EventBus<ToolFiredEvent>.Publish(new ToolFiredEvent(PlayerRig.Me, Gun, Vector2.zero, direction, null));
        }

        private sealed class RecoilTable : IContentTable<RecoilDef>
        {
            private readonly RecoilDef _gun = new(new FakeRow(new Dictionary<string, float>
            {
                { "PushSpeed", 2.6f }, { "MovingFactor", 0.5f }, { "HazardMargin", 0.3f }
            }));

            public IReadOnlyList<RecoilDef> All => new[] { _gun };

            public RecoilDef Get(string id)
            {
                return TryGet(id, out var recoil) ? recoil : throw new KeyNotFoundException(id);
            }

            public bool TryGet(string id, out RecoilDef definition)
            {
                definition = id == Gun ? _gun : null;
                return definition != null;
            }
        }

        private sealed class FakeRow : ITableRow
        {
            private readonly Dictionary<string, float> _values;

            public FakeRow(Dictionary<string, float> values)
            {
                _values = values;
            }

            public string Id => Gun;

            public bool Has(string column)
            {
                return _values.ContainsKey(column);
            }

            public string Text(string column, string fallback = "")
            {
                return fallback;
            }

            public float Float(string column, float fallback = 0f)
            {
                return _values.TryGetValue(column, out var value) ? value : fallback;
            }

            public int Int(string column, int fallback = 0)
            {
                return fallback;
            }

            public bool Bool(string column, bool fallback = false)
            {
                return fallback;
            }

            public IReadOnlyList<string> List(string column)
            {
                return Array.Empty<string>();
            }
        }
    }
}
