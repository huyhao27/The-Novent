using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Interaction;
using Novent.Gameplay.StationViews;
using Novent.Tests.Gameplay.Trade;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.StationViews
{
    public sealed class StationDoorsTests
    {
        private const string West = "west";
        private const string East = "east";
        private const string Hub = StationLayoutSettings.Hub;
        private const float Close = 0.001f;

        private StationPlan _plan;
        private StationDoors _doors;
        private Vector2 _door;

        [SetUp]
        public void SetUp()
        {
            _plan = new StationPlan(new StationLayoutSettings
            {
                Spaces = new[]
                {
                    new SpacePlan(Hub, 0f, 0f, 8f, 8f),
                    new SpacePlan(West, -7f, 0f, 4f, 4f),
                    new SpacePlan(East, 7f, 0f, 4f, 4f),
                    new SpacePlan("west-way", -4.5f, 0f, 3.5f, 1.5f),
                    new SpacePlan("east-way", 4.5f, 0f, 3.5f, 1.5f)
                },
                Spots = new[] { new RoomSpotPlan(West, -7f, 0f, -5f, 0f), new RoomSpotPlan(East, 7f, 0f, 5f, 0f) },
                Furniture = System.Array.Empty<FurniturePlan>(),
                Residents = System.Array.Empty<ResidentPlan>()
            });
            _doors = new StationDoors(_plan, StationRig.Content);
            _door = _doors.PositionOf(West);
        }

        [Test]
        public void Step_ApproachAndRetreat_UsesBothRoofThresholds()
        {
            _doors.Step(null, AtDistance(2.1f), 0f, false);
            Assert.That(_doors.ShareOf(West), Is.Zero);

            _doors.Step(null, AtDistance(1.79f), 0.35f, false);
            _doors.Step(null, AtDistance(2.39f), 0.35f, false);
            Assert.That(_doors.ShareOf(West), Is.EqualTo(1f));
            Assert.That(_doors.ShareOf(East), Is.Zero);

            _doors.Step(null, AtDistance(2.41f), 0.35f, false);
            Assert.That(_doors.ShareOf(West), Is.Zero);
        }

        [Test]
        public void Step_WakingUpBesideTheBed_ShowsTheHubToo()
        {
            var doors = new StationDoors(new StationPlan(new StationLayoutSettings()), StationRig.Content);

            doors.Step(StationRooms.CryoPods, new Vector2(-6.4f, 8.9f), 0f, false);

            Assert.That(doors.ShareOf(Hub), Is.EqualTo(1f));
        }

        [Test]
        public void Step_ReenterWhileClosing_ReversesFromCurrentOpacity()
        {
            _doors.Step(null, _door, 0f, false);
            _doors.Step(null, AtDistance(3f), 0.175f, false);
            Assert.That(_doors.ShareOf(West), Is.EqualTo(0.5f).Within(Close));

            _doors.Step(null, AtDistance(1f), 0.0875f, false);
            Assert.That(_doors.ShareOf(West), Is.EqualTo(0.75f).Within(Close));
        }

        [Test]
        public void Step_ReducedMotion_SnapsBothWays()
        {
            _doors.Step(null, AtDistance(3f), 0f, false);
            _doors.Step(null, _door, 0f, true);
            Assert.That(_doors.ShareOf(West), Is.EqualTo(1f));

            _doors.Step(null, AtDistance(3f), 0f, true);
            Assert.That(_doors.ShareOf(West), Is.Zero);
        }

        [Test]
        public void Step_InSideRoom_KeepsItOpenAndUsesNearestDoorForHub()
        {
            // The east door can keep the hub open even while the current room is west.
            _doors.Step(West, _doors.PositionOf(East), 0f, true);
            Assert.That(_doors.ShareOf(West), Is.EqualTo(1f));
            Assert.That(_doors.ShareOf(Hub), Is.EqualTo(1f));

            _doors.Step(West, _door + Vector2.left * 3f, 0f, true);
            Assert.That(_doors.ShareOf(West), Is.EqualTo(1f));
            Assert.That(_doors.ShareOf(Hub), Is.Zero);
        }

        [Test]
        public void Step_NearDoor_NameHasHysteresisAndHidesAfterCrossing()
        {
            _doors.Step(null, AtDistance(2.6f), 0f, false);
            Assert.That(_doors.NamedRoom, Is.Null);
            _doors.Step(null, AtDistance(2.49f), 0f, false);
            Assert.That(_doors.NamedRoom, Is.EqualTo(West));
            _doors.Step(null, AtDistance(2.69f), 0f, false);
            Assert.That(_doors.NamedRoom, Is.EqualTo(West));
            _doors.Step(null, AtDistance(2.71f), 0f, false);
            Assert.That(_doors.NamedRoom, Is.Null);

            _doors.Step(null, _door, 0f, false);
            _doors.Step(West, _door, 0f, false);
            Assert.That(_doors.NamedRoom, Is.Null);
            _doors.Step(West, _door + Vector2.left * 3f, 0f, false);
            _doors.Step(West, _door, 0f, false);
            Assert.That(_doors.NamedRoom, Is.EqualTo(West));
        }

        [Test]
        public void Step_TwoWalkersOnOnePlan_KeepIndependentRoomsAndRoofs()
        {
            var first = new FakeWalker();
            var second = new FakeWalker();
            var firstPresence = PresenceFor(first);
            var secondPresence = PresenceFor(second);
            var secondDoors = new StationDoors(_plan, StationRig.Content);
            first.Position = _plan.Space(West).Plan.Center;
            second.Position = _plan.Space(East).Plan.Center;

            _doors.Step(firstPresence.CurrentRoom, first.Position, 0f, true);
            secondDoors.Step(secondPresence.CurrentRoom, second.Position, 0f, true);
            Assert.That(_doors.CurrentRoom, Is.EqualTo(West));
            Assert.That(secondDoors.CurrentRoom, Is.EqualTo(East));

            first.Position = Vector2.zero;
            _doors.Step(firstPresence.CurrentRoom, first.Position, 0f, true);
            Assert.That(first.Room, Is.SameAs(second.Room));
            Assert.That(_doors.CurrentRoom, Is.Null);
            Assert.That(_doors.ShareOf(East), Is.Zero);
            Assert.That(secondDoors.CurrentRoom, Is.EqualTo(East));
            Assert.That(secondDoors.ShareOf(East), Is.EqualTo(1f));
        }

        [TestCase(Hub)]
        [TestCase(West)]
        [TestCase(East)]
        public void SizeForRoom_InPlace_UsesOneStationSize(string room)
        {
            var settings = new StationViewsSettings();
            Assert.That(StationCameraTarget.SizeForRoom(room, true, settings.CameraSize, 5.1f), Is.EqualTo(5.7f));
        }

        private Vector2 AtDistance(float distance) => _door + Vector2.right * distance;

        private StationPresence PresenceFor(FakeWalker walker)
        {
            var interactions = new Interactions(new FakeCommands());
            var presence = new StationPresence(_plan, walker, interactions, new StationInteractions(_plan, new FakeRooms()));
            presence.Enter(StationSpawn.Bed);
            return presence;
        }
    }
}
