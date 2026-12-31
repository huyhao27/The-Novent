using System.Collections.Generic;
using System.Linq;
using Novent.Core.Session;
using Novent.Gameplay.Creatures;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    public class CreatureSpawnTests
    {
        private CreatureTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = new CreatureTestWorld(useProjectTables: true);
            _world.AddPlayer(55f, 35f);
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void EnterScene_SiteWithCount_SpawnsThatManyWithStableIds()
        {
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 10f, 10f, 3, "A")));

            Assert.That(_world.System.Active.Select(c => c.Id), Is.EqualTo(new[] { "A:0", "A:1", "A:2" }));
        }

        [TestCase(1, new[] { "A:1", "A:2" })]
        [TestCase(3, new string[0])]
        public void EnterScene_AnimalsAlreadyTakenToday_AreNotBack(int lost, string[] expected)
        {
            var site = CreatureTestWorld.Site("DL-G01", 10f, 10f, 3, "A");
            site.Lost = lost;

            _world.StartTrip(CreatureTestWorld.Belt(site));

            Assert.That(_world.System.Active.Select(c => c.Id), Is.EqualTo(expected));
        }

        [Test]
        public void EnterScene_SiteWithoutCount_RollsWithinGroupSize()
        {
            var sizes = new HashSet<int>();
            for (uint seed = 1; seed <= 40; seed++)
            {
                _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G04", 10f, 10f, 0)), seed);
                sizes.Add(_world.System.Active.Count);
            }

            var stats = _world.Animal(0).Species.Definition.Stats;
            Assert.That(sizes, Is.EquivalentTo(Enumerable.Range(stats.MinGroupSize, stats.MaxGroupSize - stats.MinGroupSize + 1)));
        }

        [Test]
        public void EnterScene_AnySpecies_WeightIsInRange()
        {
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 10f, 10f, 30)));

            var stats = _world.Animal(0).Species.Definition.Stats;
            foreach (var creature in _world.System.Active)
            {
                Assert.That(creature.WeightGrams, Is.InRange(stats.MinWeightKg * 1000f - 1f, stats.MaxWeightKg * 1000f + 1f));
                Assert.That(creature.WeightGrams % 10, Is.Zero);
            }
        }

        [Test]
        public void EnterScene_SameSeed_GivesSameAnimals()
        {
            var scene = CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 10f, 10f, 0, "A"), CreatureTestWorld.Site("DL-G05", 30f, 10f, 1, "B"));
            _world.StartTrip(scene, seed: 7);
            var first = _world.System.Active.Select(c => (c.Id, c.Position, c.WeightGrams)).ToList();

            _world.StartTrip(scene, seed: 7);

            Assert.That(_world.System.Active.Select(c => (c.Id, c.Position, c.WeightGrams)), Is.EqualTo(first));
        }

        [Test]
        public void EnterScene_AnotherSiteAdded_LeavesTheOthersAlone()
        {
            var site = CreatureTestWorld.Site("DL-G01", 10f, 10f, 0, "A");
            _world.StartTrip(CreatureTestWorld.Belt(site));
            var alone = _world.System.Active.Select(c => c.Position).ToList();

            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G05", 30f, 10f, 1, "B"), site));

            Assert.That(_world.System.Active.Where(c => c.SpeciesId == "DL-G01").Select(c => c.Position), Is.EqualTo(alone));
        }

        [Test]
        public void EnterScene_BackFromCinder_FindsBeltAsItWasLeft()
        {
            var belt = CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G05", 10f, 10f, 1));
            _world.StartTrip(belt);
            _world.Hit("S:0", 10f);
            _world.Run(1f);
            var eel = _world.Animal(0);
            var position = eel.Position;

            _world.System.EnterScene(CreatureTestWorld.Cinder());
            Assert.That(_world.System.TryGet("S:0", out _), Is.False);
            _world.Run(5f);
            _world.System.EnterScene(belt);

            Assert.That(_world.Animal(0), Is.SameAs(eel));
            Assert.That(eel.Hp, Is.EqualTo(eel.MaxHp - 10f));
            Assert.That(eel.Position, Is.EqualTo(position));
        }

        [Test]
        public void EnterScene_SolidsNearTheSite_KeepsClearOfThem()
        {
            var rock = MapSolid.Circle("R", "Asteroid", new Vector2(11f, 10f), 1f, 1f);
            var scene = CreatureTestWorld.Belt(new[] { rock }, CreatureTestWorld.Site("DL-G01", 10f, 10f, 1));
            for (uint seed = 1; seed <= 30; seed++)
            {
                _world.StartTrip(scene, seed);

                var moth = _world.Animal(0);
                Assert.That(scene.Geometry.IsFree(moth.Position, moth.Body.Radius), Is.True, $"seed {seed}");
            }
        }

        [Test]
        public void EnterScene_RoomForIt_KeepsOneUnitOfOpenWater()
        {
            var wall = MapSolid.Box("W", "Wall", new Vector2(10f, 11.5f), new Vector2(10f, 1f), 0f, 1f);
            var scene = CreatureTestWorld.Belt(new[] { wall }, CreatureTestWorld.Site("DL-G01", 10f, 9f, 12));
            _world.StartTrip(scene);

            foreach (Creature moth in _world.System.Active)
            {
                Assert.That(scene.Geometry.IsFree(moth.Position, moth.Body.Radius + 1f), Is.True, moth.Id);
            }
        }

        [Test]
        public void EnterScene_BigGroup_ScattersWiderThanASmallOne()
        {
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 20f, 20f, 3)));
            var small = _world.System.Active.Max(c => Vector2.Distance(c.Position, new Vector2(20f, 20f)));
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 20f, 20f, 25)));
            var big = _world.System.Active.Max(c => Vector2.Distance(c.Position, new Vector2(20f, 20f)));

            Assert.That(small, Is.LessThanOrEqualTo(1.5f));
            Assert.That(big, Is.InRange(2f, 3f));
        }

        [Test]
        public void EnterScene_WhileHoldingAnAnimal_LetsItGo()
        {
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 50f, 35f, 1)));
            var moth = _world.Animal(0);
            _world.Hold("S:0", true);

            _world.System.EnterScene(CreatureTestWorld.Cinder());

            Assert.That(moth.Holder, Is.Null);
        }

        [Test]
        public void EndTrip_Always_LeavesNothing()
        {
            _world.StartTrip(CreatureTestWorld.Cinder());

            _world.System.EndTrip();

            Assert.That(_world.System.Active, Is.Empty);
            Assert.That(_world.System.Boss, Is.Null);
            Assert.That(_world.System.IsRunning, Is.False);
        }

        [Test]
        public void IsRunning_OnAClient_IsFalse()
        {
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 10f, 10f, 1)));
            Assert.That(_world.System.IsRunning, Is.True);

            _world.Session = new ClientSession();

            Assert.That(_world.System.IsRunning, Is.False);
        }

        [Test]
        public void Resolve_UnknownBehaviour_ThrowsNamingIt()
        {
            var registry = BehaviorRegistry.CreateDefault();

            Assert.That(() => registry.Resolve(new[] { "bhv_typo" }), Throws.Exception.With.Message.Contains("bhv_typo"));
        }

        [Test]
        public void Step_SixtyCalmAnimals_AllocatesNothing()
        {
            _world.StartTrip(CreatureTestWorld.Belt(
                CreatureTestWorld.Site("DL-G01", 10f, 10f, 20, "A"),
                CreatureTestWorld.Site("DL-G04", 25f, 10f, 20, "B"),
                CreatureTestWorld.Site("DL-G02", 10f, 30f, 20, "C")));
            _world.Run(5f);

            var before = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 500; i++)
            {
                _world.System.Step(CreatureTestWorld.StepSeconds);
            }

            Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        private sealed class ClientSession : INetSession
        {
            public bool IsHost => false;
            public PlayerId LocalPlayer => PlayerId.Local;
            public IReadOnlyList<PlayerId> Players => new[] { PlayerId.Local };
            public int WorldSeed => 1;

            public event System.Action<PlayerId> PlayerJoined
            {
                add { }
                remove { }
            }

            public event System.Action<PlayerId> PlayerLeft
            {
                add { }
                remove { }
            }
        }
    }
}
