using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.StationViews;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.StationViews
{
    public sealed class StationWalkTests
    {
        private StationRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new StationRig();
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
        }

        [Test]
        public void Walk_FromTheBedToEveryRoom_ShowsItsPromptAndOpensIt()
        {
            foreach (var spot in _rig.Plan.Spots)
            {
                _rig.Presence.Enter(StationSpawn.Bed);
                _rig.Opened.Clear();
                _rig.Step(Vector2.zero);

                Assert.That(_rig.WalkTo(spot), Is.LessThan(12f), spot.RoomId);
                _rig.Step(Vector2.zero, true);

                Assert.That(_rig.Opened, Is.EqualTo(new[] { spot.RoomId }));
                _rig.Presence.Leave();
            }
        }

        [Test]
        public void Walk_BetweenTheFarthestRooms_TakesUnderFifteenSeconds()
        {
            var longest = 0f;
            foreach (var from in _rig.Plan.Spots)
            {
                var ways = _rig.WaysTo(from.Position);
                foreach (var to in _rig.Plan.Spots)
                {
                    longest = Mathf.Max(longest, ways.DistanceFrom(to.Position));
                }
            }

            var seconds = longest / _rig.Numbers.JogSpeed;
            TestContext.WriteLine($"Longest walk: {longest:0.0} u, {seconds:0.0} s");
            Assert.That(seconds, Is.InRange(5f, 15f));
        }

        [Test]
        public void Prompt_BrokenRoom_OffersTheRepair()
        {
            var spot = SpotOf(GameIds.RoomWorkshop);
            _rig.Rooms.Broken.Add(spot.RoomId);
            _rig.Presence.Enter(StationSpawn.Bed);

            _rig.WalkTo(spot);

            Assert.That(_rig.Interactions.Prompts[0].Label.Key, Is.EqualTo("stationviews.repair.KH05"));
            Assert.That(_rig.Interactions.Prompts[0].Kind, Is.EqualTo(InteractionKinds.Room));
        }

        [Test]
        public void Spots_Neighbours_NeverOverlap()
        {
            var spots = _rig.Plan.Spots;
            for (var i = 0; i < spots.Count; i++)
            {
                for (var k = i + 1; k < spots.Count; k++)
                {
                    Assert.That(Vector2.Distance(spots[i].Position, spots[k].Position),
                        Is.GreaterThan(_rig.Plan.InteractRange * 2f));
                }
            }
        }

        [Test]
        public void Priority_Always_IsBelowEveryTripInteraction()
        {
            foreach (var field in typeof(InteractionPriority).GetFields())
            {
                if (field.IsLiteral)
                {
                    Assert.That((int)field.GetRawConstantValue(), Is.GreaterThan(StationInteractions.Priority), field.Name);
                }
            }
        }

        [Test]
        public void Enter_KeyStillHeldFromBefore_OpensNothing()
        {
            _rig.Commands.Command.InteractHeld = true;
            _rig.Presence.Enter(StationSpawn.Airlock);

            _rig.Step(Vector2.zero, true);
            _rig.Step(Vector2.zero, true);

            Assert.That(_rig.Opened, Is.Empty);
        }

        [Test]
        public void Leave_AfterAnotherSpaceTookTheWalker_LeavesItAlone()
        {
            _rig.Presence.Enter(StationSpawn.Bed);
            _rig.Presence.Leave();
            _rig.Walker.Enter(_rig.Plan.Geometry, Vector2.zero, Vector2.up);

            _rig.Presence.Leave();

            Assert.That(_rig.Walker.IsActive);
        }

        [Test]
        public void Arrival_AfterEachWayHome_PicksItsSpawn()
        {
            using var arrival = new StationArrival();
            Assert.That(arrival.Next, Is.EqualTo(StationSpawn.Bed));

            EventBus<TradeStartedEvent>.Publish(new TradeStartedEvent());
            Assert.That(arrival.Next, Is.EqualTo(StationSpawn.Port));

            EventBus<TripEndedEvent>.Publish(default);
            Assert.That(arrival.Next, Is.EqualTo(StationSpawn.Airlock));

            EventBus<DayStartedEvent>.Publish(default);
            Assert.That(arrival.Next, Is.EqualTo(StationSpawn.Bed));
        }

        [Test]
        public void Status_FollowsMilestoneAndMaterials()
        {
            var story = new FakeMilestones();
            const string room = GameIds.RoomWorkshop;
            Assert.That(Read(), Is.EqualTo(RoomState.Working));

            _rig.Rooms.Broken.Add(room);
            Assert.That(Read(), Is.EqualTo(RoomState.Locked));

            story.Reached.Add(GameIds.MilestoneIngrid);
            Assert.That(Read(), Is.EqualTo(RoomState.Broken));

            _rig.Rooms.Affordable.Add(room);
            Assert.That(Read(), Is.EqualTo(RoomState.Repairable));

            RoomState Read() => RoomStatus.Read(room, _rig.Rooms, story, StationRig.Content).State;
        }

        [Test]
        public void Status_EveryNote_HasText()
        {
            var story = new FakeMilestones();
            var notes = new List<TextRef>();
            foreach (var room in StationRig.Content.Rooms.All)
            {
                _rig.Rooms.Broken.Add(room.Id);
                notes.Add(RoomStatus.Read(room.Id, _rig.Rooms, story, StationRig.Content).Note);
            }
            foreach (var note in notes)
            {
                Assert.That(StationRig.Texts.Has(note.Key), note.Key);
            }
        }

        private StationSpot SpotOf(string roomId)
        {
            foreach (var spot in _rig.Plan.Spots)
            {
                if (spot.RoomId == roomId)
                {
                    return spot;
                }
            }
            throw new KeyNotFoundException(roomId);
        }
    }
}
