using System.Linq;
using NUnit.Framework;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Core.Session;
using Novent.Gameplay.Gear.Cargo;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Storage;
using Novent.Tests.Gameplay.Gear.Fakes;
using UnityEngine;

namespace Novent.Tests.Gameplay.Gear
{
    public class CargoTests
    {
        private const string Plate = "RES-101";
        private const string Cable = "RES-102";
        private const string Ore = "RES-103";
        private const string Board = "RES-104";
        private const string LooseScrap = "SLV-101";
        private const string IronVein = "SLV-102";

        private GearRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new GearRig(equipment => equipment.CargoGrams = 1000);
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
        }

        [Test]
        public void Add_MixedItems_CountsWholeGramsLikeTheDemo()
        {
            var hold = new CargoHold(GearRig.Content, 30000, 2);

            Assert.That(hold.Add(Ore, 30), Is.EqualTo(23));
            Assert.That(hold.UsedGrams, Is.EqualTo(29600));
            Assert.That(hold.Add(Board, 9), Is.EqualTo(1));
            Assert.That(hold.UsedGrams, Is.EqualTo(29900));
            Assert.That(hold.Add(Plate, 9), Is.Zero);
            Assert.That(hold.Add(Cable, 2), Is.Zero);
        }

        [Test]
        public void Add_BlueprintInFullHold_WeighsNothing()
        {
            var hold = new CargoHold(GearRig.Content, 0, 0);

            Assert.That(hold.Add("BPR-111", 1), Is.EqualTo(1));
            Assert.That(hold.UsedGrams, Is.Zero);
        }

        [Test]
        public void FitCount_BottlesHeavierThanCapacity_IsZeroNotNegative()
        {
            Assert.That(new CargoHold(GearRig.Content, 1500, 2).FitCount(Board, 5), Is.Zero);
        }

        [Test]
        public void TryAdd_ManySpecimens_OnlyWeightLimitsTheBag()
        {
            var hold = new CargoHold(GearRig.Content, 30000, 0);
            for (var i = 0; i < 30; i++)
            {
                Assert.That(hold.TryAdd(new Specimen { Id = $"s{i}", WeightGrams = 1000 }), Is.True);
            }

            Assert.That(hold.Specimens, Has.Count.EqualTo(30));
            Assert.That(hold.UsedGrams, Is.EqualTo(30000));
            Assert.That(hold.TryAdd(new Specimen { Id = "over", WeightGrams = 1 }), Is.False);
        }

        [Test]
        public void LooseTaken_PartFits_RestDropsWithNotice()
        {
            var node = _rig.AddNode(LooseScrap, new Vector2(1f, 0f), new ItemAmount(Cable, 4));

            _rig.TakeNode(PlayerId.Local, node.Id);

            Assert.That(_rig.Gear.Cargo.Items.Single().Quantity, Is.EqualTo(2));
            Assert.That(_rig.Collected.Single().Quantity, Is.EqualTo(2));
            Assert.That(_rig.Gear.Drops.Single().Item.Quantity, Is.EqualTo(2));
            Assert.That(_rig.Notices, Is.EqualTo(new[] { "gear.cargo-full" }));
        }

        [Test]
        public void NodeBroken_EverythingDropsForAnyone()
        {
            var node = _rig.AddNode(IronVein, new Vector2(1f, 0f), new ItemAmount(Ore, 2), new ItemAmount(Board, 1));

            _rig.TakeNode(PlayerId.Local, node.Id);

            Assert.That(_rig.Gear.Cargo.Items, Is.Empty);
            Assert.That(_rig.Gear.Drops, Has.Count.EqualTo(2));
            Assert.That(_rig.Notices, Is.Empty);
        }

        [Test]
        public void DropAndPick_PartialThenRest_NothingLostOrDoubled()
        {
            var node = _rig.AddNode(LooseScrap, Vector2.zero, new ItemAmount(Cable, 2));
            _rig.TakeNode(PlayerId.Local, node.Id);

            _rig.Requests.Send(new DropCargoRequest { ItemId = Cable, Quantity = 5 });
            Assert.That(_rig.Gear.Cargo.UsedGrams, Is.Zero);
            var drop = _rig.Gear.Drops.Single();
            Assert.That(drop.Item.Quantity, Is.EqualTo(2));

            Give(new ItemAmount(Plate, 1));
            _rig.Requests.Send(new PickDropRequest { DropId = drop.Id });
            Assert.That(drop.Item.Quantity, Is.EqualTo(1));

            _rig.Requests.Send(new PickDropRequest { DropId = drop.Id });
            Assert.That(drop.Item.Quantity, Is.EqualTo(1));
            Assert.That(_rig.Notices, Is.EqualTo(new[] { "gear.cargo-full" }));

            _rig.Requests.Send(new DropCargoRequest { ItemId = Plate, Quantity = 1 });
            _rig.Requests.Send(new PickDropRequest { DropId = drop.Id });
            Assert.That(_rig.Gear.Cargo.Items.Single().Quantity, Is.EqualTo(2));
            Assert.That(_rig.Gear.Drops.Single().Item.ItemId, Is.EqualTo(Plate));
        }

        [Test]
        public void DropCargo_NothingOrNegative_Ignored()
        {
            _rig.Requests.Send(new DropCargoRequest { ItemId = Cable, Quantity = 1 });
            Give(new ItemAmount(Cable, 1));
            _rig.Requests.Send(new DropCargoRequest { ItemId = Cable, Quantity = -1 });
            _rig.Requests.Send(new DropCargoRequest { SpecimenId = "nope" });

            Assert.That(_rig.Gear.Drops, Is.Empty);
            Assert.That(_rig.Gear.Cargo.Items.Single().Quantity, Is.EqualTo(1));
        }

        [Test]
        public void Pick_TooFarOrOtherSpace_Refused()
        {
            var node = _rig.AddNode(IronVein, new Vector2(6f, 0f), new ItemAmount(Board, 1));
            _rig.TakeNode(PlayerId.Local, node.Id);
            var drop = _rig.Gear.Drops.Single();

            _rig.Requests.Send(new PickDropRequest { DropId = drop.Id });
            Assert.That(_rig.Gear.Drops, Has.Count.EqualTo(1));

            _rig.Flyer.Position = drop.Position;
            _rig.Gear.EnterScene(new MapScene { Id = SceneIds.Cinder, Geometry = _rig.Geometry });
            _rig.Requests.Send(new PickDropRequest { DropId = drop.Id });
            Assert.That(_rig.Gear.Drops, Has.Count.EqualTo(1));

            _rig.Gear.EnterScene(_rig.Scene);
            _rig.Requests.Send(new PickDropRequest { DropId = drop.Id });
            Assert.That(_rig.Gear.Drops, Is.Empty);
        }

        [Test]
        public void Drops_New_DriftOutSlowDownAndRest()
        {
            var node = _rig.AddNode(IronVein, Vector2.zero, new ItemAmount(Ore, 1), new ItemAmount(Board, 1));
            _rig.TakeNode(PlayerId.Local, node.Id);

            _rig.Idle();
            AssertNear(_rig.Gear.Drops[0].Position, -0.0176974f, 0.0162111f);

            _rig.Idle(60);
            AssertNear(_rig.Gear.Drops[0].Position, -0.4512850f, 0.4133835f);
            AssertNear(_rig.Gear.Drops[1].Position, 0.0535494f, -0.6096527f);
            Assert.That(_rig.Gear.Drops[0].PreviousPosition, Is.EqualTo(_rig.Gear.Drops[0].Position));
        }

        [Test]
        public void Crew_TeammatesLoot_GoesToTheirCargoWithoutLocalMessages()
        {
            _rig.Dispose();
            _rig = new GearRig(session: new CrewSession());
            var node = _rig.AddNode(LooseScrap, Vector2.zero, new ItemAmount(Cable, 2));

            _rig.TakeNode(CrewSession.Mate, node.Id);

            Assert.That(_rig.Gear.Cargo.Items, Is.Empty);
            Assert.That(_rig.Gear.CargoOf(CrewSession.Mate).Items.Single().Quantity, Is.EqualTo(2));
            Assert.That(_rig.Collected, Is.Empty);
        }

        [Test]
        public void Crew_SamePickTwice_OnlyFirstGetsIt()
        {
            _rig.Dispose();
            _rig = new GearRig(session: new CrewSession());
            _rig.Flyers.List.Add(new FakeFlyer { Owner = CrewSession.Mate });
            var node = _rig.AddNode(IronVein, Vector2.zero, new ItemAmount(Ore, 1));
            _rig.TakeNode(PlayerId.Local, node.Id);
            var pick = new PickDropRequest { DropId = _rig.Gear.Drops.Single().Id };

            _rig.Requests.Deliver(CrewSession.Mate, pick);
            _rig.Requests.Deliver(PlayerId.Local, pick);

            Assert.That(_rig.Gear.CargoOf(CrewSession.Mate).Items, Has.Count.EqualTo(1));
            Assert.That(_rig.Gear.Cargo.Items, Is.Empty);
        }

        [Test]
        public void Client_EventsArrive_LootIsLeftToTheHost()
        {
            _rig.Dispose();
            _rig = new GearRig(session: new CrewSession { IsHost = false });
            var node = _rig.AddNode(LooseScrap, Vector2.zero, new ItemAmount(Cable, 2));

            _rig.TakeNode(PlayerId.Local, node.Id);

            Assert.That(_rig.Gear.Cargo.Items, Is.Empty);
            Assert.That(_rig.Gear.Drops, Is.Empty);
        }

        [Test]
        public void EndTrip_ClearsStateOnlyThen()
        {
            Give(new ItemAmount(Cable, 1));
            Assert.That(_rig.Gear.Cargo.Items, Has.Count.EqualTo(1));

            _rig.Gear.EndTrip();

            Assert.That(_rig.Gear.Cargo, Is.Null);
            Assert.That(_rig.Gear.Belt, Is.Null);
            Assert.That(_rig.Gear.Drops, Is.Empty);
            Assert.That(_rig.Gear.IsRunning, Is.False);
        }

        private void Give(ItemAmount item)
        {
            _rig.TakeNode(PlayerId.Local, _rig.AddNode(LooseScrap, Vector2.zero, item).Id);
        }

        private static void AssertNear(Vector2 actual, float x, float y)
        {
            Assert.That(actual.x, Is.EqualTo(x).Within(1e-5f));
            Assert.That(actual.y, Is.EqualTo(y).Within(1e-5f));
        }

        [Test]
        public void LeftoverOfANode_IsStillThereOnTheNextTrip_UntilPickedUp()
        {
            var node = _rig.AddNode(IronVein, new Vector2(1f, 0f), new ItemAmount(Cable, 1));
            _rig.TakeNode(_rig.Session.LocalPlayer, node.Id);
            Assert.That(node.Leftovers.Count, Is.EqualTo(1));

            _rig.Gear.EndTrip();
            _rig.Gear.BeginTrip(new TripContext(2, 1, default(DayPhase)));
            _rig.Gear.EnterScene(_rig.Scene);
            Assert.That(_rig.Gear.Drops.Count, Is.EqualTo(1));
            _rig.Requests.Send(new PickDropRequest { DropId = _rig.Gear.Drops[0].Id });

            Assert.That(_rig.Gear.Drops, Is.Empty);
            Assert.That(node.Leftovers[0].Item.Quantity, Is.Zero);
        }
    }
}
