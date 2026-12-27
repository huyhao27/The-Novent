using System.Collections.Generic;
using Novent.Gameplay.Creatures;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    public class PathFinderTests
    {
        private const float Radius = 0.5f;

        private readonly List<Vector2> _path = new();

        [Test]
        public void IsClear_NothingInBetween_IsTrue()
        {
            var navigation = Space(Wall(20f, 20f, 1f, 10f));

            Assert.That(navigation.Water.IsClear(new Vector2(5f, 5f), new Vector2(35f, 5f), Radius), Is.True);
            Assert.That(navigation.Water.IsClear(new Vector2(5f, 20f), new Vector2(35f, 20f), Radius), Is.False);
        }

        [Test]
        public void IsClear_GapNarrowerThanTheBody_IsFalse()
        {
            var navigation = Space(Wall(20f, 9.5f, 1f, 19f), Wall(20f, 30.4f, 1f, 21f));

            Assert.That(navigation.Water.IsClear(new Vector2(18f, 19.45f), new Vector2(22f, 19.45f), 0.3f), Is.True);
            Assert.That(navigation.Water.IsClear(new Vector2(18f, 19.45f), new Vector2(22f, 19.45f), 0.8f), Is.False);
        }

        [Test]
        public void IsClear_AcrossTheShore_IsFalse()
        {
            var shore = new MapOutline(new[] { new Vector2(2f, 2f), new Vector2(20f, 2f), new Vector2(20f, 38f), new Vector2(2f, 38f) });
            var geometry = new MapGeometry(new MapSolid[0], new Rect(0f, 0f, 40f, 40f), shore);
            var water = new OpenWater(geometry);

            Assert.That(water.IsClear(new Vector2(10f, 10f), new Vector2(18f, 10f), Radius), Is.True);
            Assert.That(water.IsClear(new Vector2(10f, 10f), new Vector2(25f, 10f), Radius), Is.False);
        }

        [Test]
        public void Find_OpenWater_IsAboutAsShortAsTheStraightLine()
        {
            var from = new Vector2(5.5f, 5.5f);
            var goal = new Vector2(30.5f, 5.5f);

            Space().Finder.Find(from, goal, Radius, _path, isStuck: false);

            Assert.That(Length(from), Is.EqualTo(25f).Within(0.01f));
            Assert.That(_path[0], Is.EqualTo(goal));
        }

        [Test]
        public void Find_WallInBetween_GoesAroundWithoutTouchingIt()
        {
            var navigation = Space(Wall(20f, 20f, 1f, 20f));
            var from = new Vector2(15f, 22f);
            var goal = new Vector2(25f, 22f);

            navigation.Finder.Find(from, goal, Radius, _path, isStuck: false);

            Assert.That(Vector2.Distance(_path[0], goal), Is.LessThan(0.8f));
            var position = from;
            for (var i = _path.Count - 1; i >= 0; i--)
            {
                Assert.That(navigation.Water.IsClear(position, _path[i], Radius), Is.True, $"point {i}");
                position = _path[i];
            }
            Assert.That(Length(from), Is.InRange(22f, 26f));
        }

        [Test]
        public void Find_GoalWalledIn_LeadsToTheNearestPlace()
        {
            var navigation = Space(Wall(20f, 17f, 8f, 1f), Wall(20f, 23f, 8f, 1f), Wall(17f, 20f, 1f, 6f), Wall(23f, 20f, 1f, 6f));
            var goal = new Vector2(20f, 20f);

            navigation.Finder.Find(new Vector2(8f, 20f), goal, Radius, _path, isStuck: false);

            Assert.That(_path, Is.Not.Empty);
            Assert.That(Vector2.Distance(_path[0], goal), Is.InRange(3f, 6f));
        }

        [Test]
        public void Find_BodyWalledIn_FindsNoWay()
        {
            var navigation = Space(MapSolid.Circle("C", "Wreck", new Vector2(20f, 20f), 5f, 1f));
            _path.Add(new Vector2(1.5f, 1.5f));

            navigation.Finder.Find(new Vector2(20f, 20f), new Vector2(30f, 20f), Radius, _path, isStuck: false);

            Assert.That(_path, Is.Empty);
        }

        [Test]
        public void Find_DoorOpensAndCloses_UsesItOnlyWhileOpen()
        {
            var door = Wall(20f, 20f, 1f, 4f);
            var navigation = Space(Wall(20f, 9f, 1f, 18f), door, Wall(20f, 28f, 1f, 12f));
            var from = new Vector2(15.5f, 20f);
            var goal = new Vector2(24.5f, 20f);

            navigation.Finder.Find(from, goal, Radius, _path, isStuck: false);
            var closed = Length(from);
            door.IsBlocking = false;
            _path.Clear();
            navigation.Finder.Find(from, goal, Radius, _path, isStuck: false);
            var open = Length(from);
            door.IsBlocking = true;
            _path.Clear();
            navigation.Finder.Find(from, goal, Radius, _path, isStuck: false);

            Assert.That(open, Is.LessThan(11f));
            Assert.That(closed, Is.GreaterThan(20f));
            Assert.That(Length(from), Is.EqualTo(closed));
        }

        [Test]
        public void Find_StuckOnItsWay_TakesTheOtherSide()
        {
            // The way below is only a little longer, so avoiding the first one is enough to switch.
            var navigation = Space(Wall(20f, 20.5f, 1f, 9f));
            var from = new Vector2(16.5f, 20.5f);
            var goal = new Vector2(24.5f, 20.5f);
            navigation.Finder.Find(from, goal, Radius, _path, isStuck: false);
            var isAbove = IsPassingAbove(20.5f);

            navigation.Finder.Find(from, goal, Radius, _path, isStuck: false);
            Assert.That(IsPassingAbove(20.5f), Is.EqualTo(isAbove));

            navigation.Finder.Find(from, goal, Radius, _path, isStuck: true);
            Assert.That(IsPassingAbove(20.5f), Is.Not.EqualTo(isAbove));
        }

        [Test]
        public void Find_Again_AllocatesNothing()
        {
            var navigation = Space(Wall(20f, 20f, 1f, 20f));
            navigation.Finder.Find(new Vector2(15f, 20f), new Vector2(25f, 20f), Radius, _path, isStuck: false);

            var before = System.GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 50; i++)
            {
                navigation.Finder.Find(new Vector2(15f, 20f), new Vector2(25f, 20f), Radius, _path, isStuck: i % 2 == 0);
            }

            Assert.That(System.GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        [Test]
        public void TurnToClear_NothingAhead_IsZero()
        {
            Assert.That(Space().Water.TurnToClear(new Vector2(20f, 20f), Vector2.right, 1.7f, Radius, 1f), Is.Zero);
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void TurnToClear_WallAhead_TurnsToItsOwnSide(float side)
        {
            var water = Space(Wall(22f, 20f, 2f, 20f)).Water;

            var turn = water.TurnToClear(new Vector2(20.4f, 20f), Vector2.right, 1.7f, Radius, side);

            Assert.That(turn * side, Is.EqualTo(Mathf.PI / 2f).Within(1e-4f));
        }

        private static CreatureNavigation Space(params MapSolid[] solids)
        {
            return new CreatureNavigation(new MapGeometry(solids, new Rect(0f, 0f, 40f, 40f)), new NavigationSettings());
        }

        private static MapSolid Wall(float x, float z, float width, float depth)
        {
            return MapSolid.Box($"{x}|{z}", "Wall", new Vector2(x, z), new Vector2(width, depth), 0f, 1f);
        }

        private bool IsPassingAbove(float z)
        {
            foreach (var point in _path)
            {
                if (Mathf.Abs(point.y - z) > 3f)
                {
                    return point.y > z;
                }
            }
            throw new AssertionException("The path does not go around the wall.");
        }

        private float Length(Vector2 from)
        {
            var length = 0f;
            for (var i = _path.Count - 1; i >= 0; i--)
            {
                length += Vector2.Distance(from, _path[i]);
                from = _path[i];
            }
            return length;
        }
    }
}
