using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Creatures;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Story;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    /// <summary>Swimming around solids, getting stuck, running into walls and sleeping far from everyone.</summary>
    public class CreatureMovementTests
    {
        private readonly List<CreatureBumpedEvent> _bumps = new();
        private CreatureTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = new CreatureTestWorld(isExact: true);
            _bumps.Clear();
            EventBus<CreatureBumpedEvent>.Subscribe(_bumps.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void Patrol_AirlockGoal_SkirtsTheRingAndCanSwimAway()
        {
            _world.Dispose();
            _world = new CreatureTestWorld(isExact: true, useProjectTables: true);
            _world.AddPlayer(23f, 23f);
            var scene = CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 23f, 20f, 1));
            scene.AirlockPoint = new Vector2(10f, 20f);
            scene.CreatureEmberRadius = 10f;
            _world.StartTrip(scene);
            var moth = _world.Animal(0);
            moth.Roaming.Goal = scene.AirlockPoint;
            moth.Roaming.GoalSeconds = 20f;

            _world.Run(4f);

            Assert.That(moth.Position.x, Is.GreaterThanOrEqualTo(20f + moth.Body.Radius - 0.001f));
            Assert.That(moth.Position.x, Is.LessThan(23f));
            Assert.That(scene.Geometry.IsFree(scene.AirlockPoint.Value, moth.Body.Radius), Is.True);

            var edge = moth.Position.x;
            moth.Roaming.Goal = new Vector2(28f, 20f);
            moth.Roaming.GoalSeconds = 20f;
            _world.Run(1f);

            Assert.That(moth.Position.x, Is.GreaterThan(edge));
        }

        [Test]
        public void Return_WallInBetween_FindsItsWayHome()
        {
            var eel = StartEel(new Vector2(55f, 38f), Wall(20f, 20f, 1f, 16f));
            _world.Place(0, 25f, 20f, 180f);
            eel.SetMode(CreatureMode.Returning);

            _world.Run(20f);

            Assert.That(eel.Mode, Is.EqualTo(CreatureMode.Calm));
            Assert.That(Vector2.Distance(eel.Position, eel.Group.Anchor), Is.LessThan(0.6f));
        }

        [Test]
        public void Return_NoWayHome_SettlesWhereItIs()
        {
            var eel = StartEel(new Vector2(55f, 38f), Box(new Vector2(15f, 20f), 3f));
            _world.Place(0, 25f, 20f, 180f);
            eel.SetMode(CreatureMode.Returning);

            _world.Run(20f);

            Assert.That(eel.Mode, Is.EqualTo(CreatureMode.Calm));
            Assert.That(eel.Position.x, Is.GreaterThan(18f));
            Assert.That(Vector2.Distance(eel.Roaming.Home, eel.Position), Is.LessThan(0.5f));
        }

        [Test]
        public void Chase_StuckForTheGiveUpTime_ReturnsHome()
        {
            // Boxed in while the player stays in reach but too far to attack: only being stuck can end the chase.
            var eel = StartEel(new Vector2(21f, 20f), Box(new Vector2(15f, 20f), 1.2f));
            eel.SetMode(CreatureMode.Alert);
            RunUntil(() => eel.Mode == CreatureMode.Chasing, 2f);
            var begin = _world.Time;

            RunUntil(() => eel.Mode != CreatureMode.Chasing, 10f);

            var movement = eel.Species.Definition.Movement;
            Assert.That(eel.Mode, Is.EqualTo(CreatureMode.Returning));
            Assert.That(_world.Time - begin, Is.InRange(movement.StuckGiveUpSeconds, movement.StuckGiveUpSeconds + 2f));
        }

        [Test]
        public void StuckWatch_GetsNowhere_CountsWholeStretches()
        {
            var watch = new StuckWatch(0.5f, 0.3f);
            var isReported = false;
            for (var i = 0; i < 25; i++)
            {
                Assert.That(isReported, Is.False);
                isReported = watch.Add(Vector2.zero, Vector2.zero, 0.05f, 0.02f);
            }
            Assert.That(isReported, Is.True);
            Assert.That(watch.Seconds, Is.EqualTo(0.5f).Within(1e-3f));

            for (var i = 0; i < 25; i++)
            {
                watch.Add(new Vector2(i * 0.05f, 0f), new Vector2((i + 1) * 0.05f, 0f), 0.05f, 0.02f);
            }
            Assert.That(watch.Seconds, Is.Zero);
        }

        [Test]
        public void Rush_IntoAWall_StopsStunsAndReports()
        {
            // A wall too low to hide the player: it attacks across, but its body cannot pass.
            var wall = MapSolid.Box("LOW", "Wall", new Vector2(18.25f, 20f), new Vector2(0.5f, 12f), 0f, 0f);
            var eel = StartEel(new Vector2(19f, 20f), wall);

            RunUntil(() => eel.Mood == CreatureMood.Attacking, 5f);
            RunUntil(() => eel.Mood == CreatureMood.Recovering, 1f);
            var hitAt = _world.Time;

            Assert.That(_bumps, Has.Count.EqualTo(1));
            Assert.That(_bumps[0].CreatureId, Is.EqualTo(eel.Id));
            Assert.That(_bumps[0].SpeciesId, Is.EqualTo("DL-G05"));
            Assert.That(_bumps[0].Direction.x, Is.EqualTo(1f).Within(0.05f));
            Assert.That(_bumps[0].Position.x, Is.EqualTo(18f).Within(0.1f));
            Assert.That(eel.Position.x, Is.LessThan(18f));

            var expected = eel.Attacks.Run.RecoverySeconds;
            RunUntil(() => eel.Mood != CreatureMood.Recovering, 5f);
            Assert.That(_world.Time - hitAt, Is.EqualTo(expected).Within(0.03f));
            Assert.That(expected, Is.EqualTo(0.8f + eel.Species.Definition.Movement.WallStunSeconds).Within(1e-4f));
        }

        [Test]
        public void Rush_NothingInTheWay_ReportsNoBump()
        {
            var eel = StartEel(new Vector2(18.5f, 20f));

            RunUntil(() => eel.Mood == CreatureMood.Recovering, 5f);

            Assert.That(_bumps, Is.Empty);
        }

        [Test]
        public void Sleep_CalmAndFarFromEveryone_StaysAsItIs()
        {
            StartWandering(new Vector2(59f, 20f), new Vector2(59f, 25f));
            var moth = _world.Animal(0);
            var position = moth.Position;

            _world.Run(5f);

            Assert.That(moth.IsAsleep, Is.True);
            Assert.That(moth.Position, Is.EqualTo(position));
            Assert.That(moth.PreviousPosition, Is.EqualTo(position));
        }

        [Test]
        public void Sleep_OnePlayerOfTheCrewComesNear_WakesUp()
        {
            StartWandering(new Vector2(59f, 20f), new Vector2(59f, 25f));
            var moth = _world.Animal(0);
            var position = moth.Position;
            _world.Run(1f);

            _world.Flyers.List[1].Position = new Vector2(40f, 20f);
            _world.Run(3f);

            Assert.That(moth.IsAsleep, Is.False);
            Assert.That(moth.Position, Is.Not.EqualTo(position));
        }

        [Test]
        public void Sleep_HitFromFarAway_WakesUpAndReacts()
        {
            StartWandering(new Vector2(59f, 20f));
            var moth = _world.Animal(0);
            _world.Run(1f);

            _world.Hit(moth.Id, 1f);
            _world.Step();

            Assert.That(moth.IsAsleep, Is.False);
            Assert.That(moth.Mood, Is.EqualTo(CreatureMood.Fleeing));
        }

        [Test]
        public void CaptureLesson_AfterMooring_StopsOnlyNearestDriftmothForTwentySeconds()
        {
            _world.Story.Reach(GameIds.MilestoneMoored);
            _world.AddPlayer(10f, 22f);
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 10f, 20f, 2)));
            _world.Place(1, 13f, 20f, 0f);
            var nearest = _world.Animal(0);
            var other = _world.Animal(1);
            var start = nearest.Position;
            var otherStart = other.Position;
            _world.Step();
            _world.Hit(nearest.Id, 1f);
            other.SetMode(CreatureMode.Fleeing, 1f);

            _world.Run(19.96f);
            Assert.That(nearest.Position, Is.EqualTo(start));
            Assert.That(other.Position, Is.Not.EqualTo(otherStart));
            Assert.That(_world.Story.HasFlag(StoryFlags.CaptureLessonDone), Is.False);

            _world.Step();
            Assert.That(_world.Story.HasFlag(StoryFlags.CaptureLessonDone), Is.True);
            Assert.That(nearest.Position, Is.EqualTo(start));
            nearest.SetMode(CreatureMode.Fleeing, 1f);
            _world.Step();
            Assert.That(nearest.Position, Is.Not.EqualTo(start));
        }

        [Test]
        public void CaptureLesson_LeavingRange_PausesCountdownForTheSameDriftmoth()
        {
            _world.Story.Reach(GameIds.MilestoneMoored);
            var flyer = _world.AddPlayer(10f, 22f);
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 10f, 20f, 1)));
            var animal = _world.Animal(0);
            _world.Run(10f);
            var start = animal.Position;

            flyer.Position = start + (Vector2.up * 8f);
            _world.Run(20f);
            Assert.That(animal.Position, Is.EqualTo(start));
            Assert.That(_world.Story.HasFlag(StoryFlags.CaptureLessonDone), Is.False);

            flyer.Position = animal.Position + Vector2.up;
            _world.Run(9.98f);
            Assert.That(animal.Position, Is.EqualTo(start));
            Assert.That(_world.Story.HasFlag(StoryFlags.CaptureLessonDone), Is.False);
            _world.Step();
            Assert.That(_world.Story.HasFlag(StoryFlags.CaptureLessonDone), Is.True);
        }

        [TestCase(false, false)]
        [TestCase(true, true)]
        public void CaptureLesson_BeforeMooringOrAfterLearning_DriftmothKeepsSwimming(bool isMoored, bool hasLearned)
        {
            if (isMoored)
            {
                _world.Story.Reach(GameIds.MilestoneMoored);
            }
            if (hasLearned)
            {
                _world.Story.SetFlag(StoryFlags.CaptureLessonDone);
            }
            _world.AddPlayer(10f, 22f);
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 10f, 20f, 1)));
            var animal = _world.Animal(0);
            var start = animal.Position;
            animal.SetMode(CreatureMode.Fleeing, 1f);
            _world.Step();

            Assert.That(animal.Position, Is.Not.EqualTo(start));
        }

        private Creature StartEel(Vector2 player, params MapSolid[] solids)
        {
            _world.AddPlayer(player.x, player.y);
            _world.StartTrip(CreatureTestWorld.Belt(solids, CreatureTestWorld.Site("DL-G05", 15f, 20f, 1)));
            _world.Place(0, 15f, 20f, 0f);
            return _world.Animal(0);
        }

        private void StartWandering(params Vector2[] players)
        {
            _world.Dispose();
            _world = new CreatureTestWorld();
            foreach (var player in players)
            {
                _world.AddPlayer(player.x, player.y);
            }
            _world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G01", 10f, 20f, 1)));
        }

        private void RunUntil(System.Func<bool> isDone, float limit)
        {
            for (var i = Mathf.RoundToInt(limit / CreatureTestWorld.StepSeconds); i > 0 && !isDone(); i--)
            {
                _world.Step();
            }
            Assert.That(isDone(), Is.True);
        }

        private static MapSolid Wall(float x, float z, float width, float depth)
        {
            return MapSolid.Box($"{x}|{z}", "Wall", new Vector2(x, z), new Vector2(width, depth), 0f, 1f);
        }

        // Invisible blockers all around a point: seen through, never passed.
        private static MapSolid[] Box(Vector2 centre, float half)
        {
            var side = 2f * half + 1f;
            return new[]
            {
                MapSolid.Box("W", "Wall", centre + new Vector2(-half - 0.25f, 0f), new Vector2(0.5f, side), 0f, 0f),
                MapSolid.Box("E", "Wall", centre + new Vector2(half + 0.25f, 0f), new Vector2(0.5f, side), 0f, 0f),
                MapSolid.Box("S", "Wall", centre + new Vector2(0f, -half - 0.25f), new Vector2(side, 0.5f), 0f, 0f),
                MapSolid.Box("N", "Wall", centre + new Vector2(0f, half + 0.25f), new Vector2(side, 0.5f), 0f, 0f)
            };
        }
    }
}
