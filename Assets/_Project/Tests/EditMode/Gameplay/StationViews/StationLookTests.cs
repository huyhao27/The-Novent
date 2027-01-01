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

        // The HUD band over the station is 100 of the 1080 canvas units on 16:9 and wider, of 1200 on 16:10.
        [TestCase(16f / 9f, 1080f)]
        [TestCase(16f / 10f, 1200f)]
        [TestCase(64f / 27f, 1080f)]
        [TestCase(43f / 18f, 1080f)]
        public void PictureFrame_AnyScreen_ShowsNoMoreAboveThePictureThanTheHudBandCovers(float aspect, float canvasHeight)
        {
            const float size = 5.7f;
            var halfView = new Vector2(size * aspect, size);

            var top = IsoView.ToScreen(PictureFrame.Clamp(new Vector2(30f, 30f), _settings.PictureHalf, halfView, _settings.TopShare)).y;

            var above = (top + size - _settings.PictureHalf.y) / (2f * size);
            Assert.That(above, Is.EqualTo(100f / canvasHeight).Within(0.001f));
            Assert.That(halfView.x, Is.LessThan(_settings.PictureHalf.x));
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
        public void RepairWave_InEveryRoom_UsesTheWebDoorAndMachineEffects()
        {
            var hub = RepairWave.Center(_plan.Space(StationLayoutSettings.Hub).Rim.Points);
            foreach (var spot in _plan.Spots)
            {
                var table = new VfxTable(StationRig.Content.Rows("VfxProfile"));
                var vfx = new VfxPlayer(table, new ShapeBatch(), new ShapeBatch());
                vfx.Step(0f, new FakeCalm());
                var rim = _plan.Space(spot.RoomId).Rim.Points;

                RepairWave.EmitMachine(vfx, spot.RoomId, spot.Position);

                Assert.That(vfx.AliveCount, Is.EqualTo(spot.RoomId == "KH07" ? 0 : 5), spot.RoomId);
                Assert.That(table.Of("room:repaired"), Is.Empty);
                var door = RepairWave.Door(rim, hub);
                for (var i = 0; i < rim.Length; i++)
                {
                    var midpoint = (rim[i] + rim[(i + 1) % rim.Length]) * 0.5f;
                    Assert.That((door - hub).sqrMagnitude, Is.LessThanOrEqualTo((midpoint - hub).sqrMagnitude));
                }
            }
        }

        [Test]
        public void RepairWave_NearWall_LightsBeforeTheFarOne()
        {
            Assert.That(RepairWave.Arrival(0f), Is.Zero);
            Assert.That(RepairWave.Arrival(0.75f), Is.EqualTo(0.425f).Within(0.001f));
            Assert.That(RepairWave.Arrival(1f), Is.EqualTo(0.85f).Within(0.001f));
        }
    }
}
