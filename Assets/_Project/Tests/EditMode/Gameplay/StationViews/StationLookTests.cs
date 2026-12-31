using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.StationViews;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.StationViews
{
    public sealed class StationLookTests
    {
        private readonly StationPlan _plan = new(new StationLayoutSettings());
        private readonly StationViewsSettings _settings = new();

        [Test]
        public void Look_OfEveryRoom_HasItsLightAndLamps()
        {
            var table = new SceneLightTable(StationRig.Content);
            foreach (var space in _plan.Spaces)
            {
                if (space.Rim == null)
                {
                    continue;
                }
                var look = new SpaceLook(space.Id);
                var isAlwaysFine = space.Id == StationRooms.Airlock || space.Id == StationRooms.Storage;
                foreach (var id in isAlwaysFine ? new[] { look.RepairedId } : new[] { look.BrokenId, look.RepairedId })
                {
                    Assert.That(table.TryGet(id, out var place), id);
                    Assert.That(place.Sources, Is.Not.Empty, id);
                    var isLit = false;
                    foreach (var lamp in place.Sources)
                    {
                        isLit |= lamp.IsMain && Vector2.Distance(lamp.Position, space.Plan.Center) < lamp.Radius;
                    }
                    Assert.That(isLit, $"The main lamp of {id} does not reach the middle of the room.");
                }
            }
        }

        [Test]
        public void Look_Quarters_AreRepairedOnceBothPeopleAreHome()
        {
            var story = new FakeMilestones();
            var rooms = new FakeRooms();
            var look = new SpaceLook(StationRooms.CryoPods);

            story.Reached.Add(GameIds.MilestoneIngrid);
            Assert.That(look.IsRepaired(rooms, story), Is.False);

            story.Reached.Add(GameIds.MilestoneLinh);
            Assert.That(look.IsRepaired(rooms, story));
        }

        [Test]
        public void Look_HubAndRooms_FollowTheRepairs()
        {
            var story = new FakeMilestones();
            var rooms = new FakeRooms();
            rooms.Broken.Add(GameIds.RoomWorkshop);

            Assert.That(new SpaceLook(StationLayoutSettings.Hub).IsRepaired(rooms, story), Is.False);
            Assert.That(new SpaceLook(GameIds.RoomWorkshop).IsRepaired(rooms, story), Is.False);
            Assert.That(new SpaceLook(GameIds.RoomEngine).IsRepaired(rooms, story));
            Assert.That(new SpaceLook(StationRooms.Airlock).IsRepaired(rooms, story));

            rooms.Broken.Clear();
            Assert.That(new SpaceLook(StationLayoutSettings.Hub).IsRepaired(rooms, story));
            Assert.That(new SpaceLook(GameIds.RoomEngine).IdOf(true), Is.EqualTo("KH13-da-sua"));
            Assert.That(new SpaceLook(StationLayoutSettings.Hub).PaintingOf(false), Is.EqualTo("HUB-broken"));
        }

        [Test]
        public void Roofs_ApproachingAWorkshopDoor_OpensItBeforeLeavingTheHub()
        {
            const string room = GameIds.RoomWorkshop;
            var doors = new StationDoors(_plan, StationRig.Content);
            var door = doors.PositionOf(room);
            doors.Step(null, _plan.Space(StationLayoutSettings.Hub).Plan.Center, 0f, false);
            doors.Step(null, door, 0.175f, false);

            Assert.That(doors.CurrentRoom, Is.Null);
            Assert.That(doors.ShareOf(room), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(doors.ShareOf(StationLayoutSettings.Hub), Is.EqualTo(1f));
        }

        [Test]
        public void RoofHeight_RoomBehind_IsHighAndBeforeIsLow()
        {
            var roofs = new RoomRoofs(_plan, _settings);

            Assert.That(roofs.HeightOf(GameIds.RoomWorkshop, StationLayoutSettings.Hub), Is.EqualTo(_settings.RoofHeights.x));
            Assert.That(roofs.HeightOf(GameIds.RoomComms, StationLayoutSettings.Hub), Is.EqualTo(_settings.RoofHeights.y));
            Assert.That(roofs.HeightOf(StationLayoutSettings.Hub, GameIds.RoomWorkshop), Is.EqualTo(_settings.RoofHeights.y));
        }

        [Test]
        public void Roofs_FarFromAllDoors_CoverEveryRoomButTheHub()
        {
            var doors = new StationDoors(_plan, StationRig.Content);
            doors.Step(null, _plan.Space(StationLayoutSettings.Hub).Plan.Center, 0f, false);
            var all = new ShapeBatch();
            new RoomRoofs(_plan, _settings).Draw(all, StationLayoutSettings.Hub, doors.ShareOf);
            Assert.That(all.Vertices, Is.Not.Empty);
            foreach (var color in all.Colors)
            {
                Assert.That(color.a, Is.EqualTo(255));
            }
        }

        [Test]
        public void PictureFrame_AtTheEdge_StopsTheView()
        {
            var halfView = new Vector2(10f, 5.7f);

            var inside = new Vector2(-3f, 2f);
            var kept = PictureFrame.Clamp(inside, _settings.PictureHalf, halfView, _settings.TopShare);
            Assert.That(Vector2.Distance(kept, inside), Is.LessThan(0.001f));

            var left = IsoView.ToScreen(PictureFrame.Clamp(new Vector2(-30f, 30f), _settings.PictureHalf, halfView, 0f));
            Assert.That(left.x - halfView.x, Is.EqualTo(-_settings.PictureHalf.x).Within(0.001f));
            var top = IsoView.ToScreen(PictureFrame.Clamp(new Vector2(30f, 30f), _settings.PictureHalf, halfView, _settings.TopShare));
            Assert.That(top.y + halfView.y, Is.GreaterThan(_settings.PictureHalf.y).And.LessThan(_settings.PictureHalf.y + 1.2f));
            // A view wider than the picture stays in its middle.
            var wide = IsoView.ToScreen(PictureFrame.Clamp(new Vector2(9f, -9f), _settings.PictureHalf, new Vector2(20f, 6f), 0f));
            Assert.That(wide.x, Is.Zero.Within(0.001f));
        }

        [Test]
        public void RepairWave_InEveryRoom_RunsFromTheMachineToTheWalls()
        {
            foreach (var spot in _plan.Spots)
            {
                var over = new ShapeBatch();
                var vfx = new VfxPlayer(new VfxTable(StationRig.Content.Rows("VfxProfile")), new ShapeBatch(), over);
                vfx.Step(0f, new FakeCalm());
                var rim = _plan.Space(spot.RoomId).Rim.Points;

                RepairWave.Emit(vfx, spot.Position, rim, _settings.RepairWaveSpeed);

                // Sparks, steam, a ring and two waves at the machine, then one line for each of the eight walls.
                Assert.That(vfx.AliveCount, Is.GreaterThanOrEqualTo(3 + rim.Length), spot.RoomId);
                Assert.That(RepairWave.Reach(spot.Position, rim), Is.InRange(1.5f, 8f), spot.RoomId);
            }
        }

        [Test]
        public void RepairWave_NearWall_LightsBeforeTheFarOne()
        {
            var machine = Vector2.zero;

            Assert.That(RepairWave.Delay(machine, new Vector2(-1f, 2f), new Vector2(1f, 2f), 5f), Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(RepairWave.Delay(machine, new Vector2(-1f, 4f), new Vector2(1f, 4f), 5f), Is.EqualTo(0.8f).Within(0.001f));
            Assert.That(RepairWave.Reach(machine, new[] { Vector2.right, Vector2.up * 3f }), Is.EqualTo(2f).Within(0.001f));
        }
    }
}
