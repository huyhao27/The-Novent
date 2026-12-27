using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.StationViews;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.StationViews
{
    public sealed class ResidentTests
    {
        private readonly FakeMilestones _story = new();
        private StationRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new StationRig();
            _story.Reached.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
        }

        [Test]
        public void Place_FollowsMilestoneAndRoom()
        {
            var ingrid = _rig.Plan.Residents[0];

            ingrid.Refresh(_rig.Rooms, _story);
            Assert.That(ingrid.IsHere, Is.False);
            Assert.That(_rig.Plan.Geometry.IsFree(ingrid.Plan.Post, 0.4f), "Nobody blocks the way before the rescue.");

            _story.Reached.Add(GameIds.MilestoneIngrid);
            _rig.Rooms.Broken.Add(GameIds.RoomWorkshop);
            ingrid.Refresh(_rig.Rooms, _story);
            Assert.That(ingrid.IsIn(StationRooms.CryoPods));
            Assert.That(ingrid.Position, Is.EqualTo(ingrid.Plan.Bunk));

            _rig.Rooms.Broken.Clear();
            ingrid.Refresh(_rig.Rooms, _story);
            Assert.That(ingrid.IsIn(GameIds.RoomWorkshop));
            Assert.That(ingrid.Position, Is.EqualTo(ingrid.Plan.Post));
        }

        [Test]
        public void Walker_CannotWalkThroughSomebody()
        {
            var ingrid = AtWork(GameIds.MilestoneIngrid, 0);
            var geometry = _rig.Plan.Geometry;
            var radius = _rig.Numbers.BodyRadius;

            Assert.That(geometry.IsFree(ingrid.Position + Vector2.right * 0.44f, radius), Is.False);
            Assert.That(geometry.IsFree(ingrid.Position + Vector2.right * 0.46f, radius), Is.True);
            Assert.That(geometry.IsFree(ingrid.Plan.Bunk, radius), Is.True);
        }

        [Test]
        public void Talk_BesideSomebody_IsOfferedAndPublished()
        {
            var linh = AtWork(GameIds.MilestoneLinh, 1);
            var talked = new List<string>();
            EventBus<ResidentTalkedEvent>.Subscribe(e => talked.Add(e.SpeakerId));
            _rig.Presence.Enter(StationSpawn.Bed);
            _rig.Walker.Enter(_rig.Plan.Geometry, linh.Position + Vector2.up * 0.6f, Vector2.down);

            _rig.Step(Vector2.zero);
            _rig.Step(Vector2.zero, true);

            Assert.That(_rig.Interactions.Prompts[0].Kind, Is.EqualTo(InteractionKinds.Talk));
            Assert.That(talked, Is.EqualTo(new[] { "linh" }));
            Assert.That(_rig.Opened, Is.Empty);
        }

        [Test]
        public void EverySpot_WithEverybodyAtWork_CanStillBeReached()
        {
            AtWork(GameIds.MilestoneIngrid, 0);
            AtWork(GameIds.MilestoneLinh, 1);
            _rig.Presence.Enter(StationSpawn.Bed);

            foreach (var spot in _rig.Plan.Spots)
            {
                Assert.That(_rig.WalkTo(spot), Is.LessThan(20f), $"{spot.RoomId}, stopped at {_rig.Walker.Position}");
            }
        }

        [Test]
        public void EverySpot_WithEverybodyInTheBunk_CanStillBeReached()
        {
            _rig.Rooms.Broken.Add(GameIds.RoomWorkshop);
            _rig.Rooms.Broken.Add(GameIds.RoomComms);
            AtWork(GameIds.MilestoneIngrid, 0);
            AtWork(GameIds.MilestoneLinh, 1);
            _rig.Presence.Enter(StationSpawn.Bed);

            foreach (var spot in _rig.Plan.Spots)
            {
                Assert.That(_rig.WalkTo(spot), Is.LessThan(20f), $"{spot.RoomId}, stopped at {_rig.Walker.Position}");
            }
        }

        [Test]
        public void Gesture_OnceInEveryTenSeconds_RunsAndReturnsToRest()
        {
            for (var round = 0; round < 5; round++)
            {
                var starts = 0;
                var last = 1;
                for (var time = round * 10f; time < round * 10f + 10f; time += 0.05f)
                {
                    var column = ResidentMotion.GestureColumn(time, 6f);
                    starts += last == 1 && column != 1 ? 1 : 0;
                    last = column;
                }

                Assert.That(starts, Is.EqualTo(1));
                Assert.That(last, Is.EqualTo(1));
            }
        }

        [Test]
        public void Look_SomebodyNear_TurnsToThem()
        {
            Assert.That(ResidentMotion.Look(Vector2.zero, IsoView.PlaneRight * 3f, true), Is.EqualTo((0, true)));
            Assert.That(ResidentMotion.Look(Vector2.zero, -IsoView.PlaneRight, true), Is.EqualTo((0, false)));
            Assert.That(ResidentMotion.Look(Vector2.zero, IsoView.PlaneRight, false), Is.EqualTo((0, true)));
            Assert.That(ResidentMotion.Look(Vector2.zero, IsoView.PlaneAway, false).Row, Is.EqualTo(1));
        }

        [Test]
        public void SpeakerFraming_SpeakerUnderTheBox_MovesThePictureUpAndAside()
        {
            var half = new Vector2(10f, 5.625f);
            var speaker = -IsoView.PlaneRight * 5f - IsoView.PlaneAway * 5f;

            var focus = SpeakerFraming.OffsetOf(speaker, Vector2.zero, half, true);

            var seen = IsoView.ToScreen(speaker - focus) * (540f / half.y);
            Assert.That(960f + seen.x, Is.EqualTo(600f).Within(0.5f));
            Assert.That(540f - seen.y, Is.EqualTo(730f).Within(0.5f));
        }

        [Test]
        public void SpeakerFraming_SpeakerInTheOpen_LeavesTheCamera()
        {
            Assert.That(SpeakerFraming.OffsetOf(Vector2.zero, Vector2.zero, new Vector2(10f, 5.625f), true).magnitude,
                Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void Cover_OnlyWhatStandsBeforeSomebody_HidesThem()
        {
            var piece = new PaintedPiece
            {
                Layer = PaintedLayer.Standing, Corner = new Vector2(-1f, 2f), Size = new Vector2(2f, 3f),
                Foot = new[] { new Vector2(-0.7f, 0.7f), new Vector2(0.7f, -0.7f) }
            };

            Assert.That(Cover.Hides(piece, IsoView.PlaneAway), Is.True);
            Assert.That(Cover.Hides(piece, -IsoView.PlaneAway), Is.False);
            Assert.That(Cover.Hides(piece, IsoView.PlaneAway + IsoView.PlaneRight * 3f), Is.False);
        }

        private StationResident AtWork(string milestoneId, int index)
        {
            _story.Reached.Add(milestoneId);
            var resident = _rig.Plan.Residents[index];
            resident.Refresh(_rig.Rooms, _story);
            return resident;
        }
    }
}
