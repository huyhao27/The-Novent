using Novent.Gameplay.Expedition;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Interaction;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Expedition
{
    public class WaysHomeTests
    {
        private ChapterRig _rig;

        [SetUp]
        public void SetUp() => _rig = new ChapterRig();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        [Test]
        public void Corridor_JustDeparted_IsNotAWayHomeYet()
        {
            _rig.Requests.Send(new Novent.Gameplay.Shared.Expedition.StartTripRequest());
            _rig.Step(FakeTripMap.InCorridor);
            Assert.That(_rig.Prompts(FakeTripMap.InCorridor), Is.Empty);

            _rig.Step(FakeTripMap.Outside);
            Assert.That(_rig.Prompts(FakeTripMap.InCorridor)[0].Kind, Is.EqualTo(InteractionKinds.Return));
            Assert.That(_rig.Prompts(FakeTripMap.Outside), Is.Empty);
        }

        [Test]
        public void RoundDoor_OutsideTheCorridor_IsStillAnExit()
        {
            var door = new Vector2(2f, 0f);
            var numbers = new DoorNumbers { Position = door, EnterRadius = 1.2f };
            var map = new FakeTripMap();
            map.Current = map.NewBelt();
            var recall = new RecallNumbers();

            Assert.That(new WaysHome(() => map, _rig.Requests, recall).IsAtExit(door), Is.False);
            Assert.That(new WaysHome(() => map, _rig.Requests, recall, new RoundDoor(numbers)).IsAtExit(door), Is.True);
        }

        [Test]
        public void Beacon_UnknownOrDark_IsNotOffered()
        {
            _rig.Depart();
            Assert.That(_rig.Prompts(FakeTripMap.AtBeacon), Is.Empty);

            _rig.Map.Beacon.IsKnown = true;
            _rig.Map.Beacon.IsActive = false;
            Assert.That(_rig.Prompts(FakeTripMap.AtBeacon), Is.Empty);
        }

        [Test]
        public void Beacon_Known_HoldsFiveSecondsAndForgivesDrift()
        {
            _rig.Depart();
            _rig.Map.Beacon.IsKnown = true;

            var option = _rig.Prompts(FakeTripMap.AtBeacon + new Vector2(1.4f, 0f))[0];
            Assert.That(option.Button, Is.EqualTo(InteractionButton.Recall));
            Assert.That(option.HoldSeconds, Is.EqualTo(5f));
            Assert.That(option.Interrupts, Is.EqualTo(InteractionInterrupts.AnyHit));

            Assert.That(_rig.Prompts(FakeTripMap.AtBeacon + new Vector2(2f, 0f)), Is.Empty);
            Assert.That(_rig.WaysHome.CanContinue(_rig.Me, option), Is.True);
            _rig.Me.Position = FakeTripMap.AtBeacon + new Vector2(2.6f, 0f);
            Assert.That(_rig.WaysHome.CanContinue(_rig.Me, option), Is.False);

            _rig.Me.Position = FakeTripMap.AtBeacon;
            _rig.WaysHome.Complete(_rig.Me, option);
            _rig.Step();
            Assert.That(_rig.Expedition.Current, Is.Null);
            Assert.That(_rig.Expedition.LastResult.ByBeacon, Is.True);
        }
    }
}
