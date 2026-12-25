using System.Collections.Generic;
using NUnit.Framework;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class PaintingTests
    {
        private const float Tolerance = 0.001f;

        [Test]
        public void OnWallAndOnFloor_AnyScreenPoint_ShowsAtThatPoint()
        {
            var screen = new Vector2(1.7f, 2.3f);
            var points = new[] { PaintedQuad.OnFloor(screen), PaintedQuad.OnWall(screen, new Vector2(8f, 8f), new Vector2(8.5f, 4f)) };

            foreach (var point in points)
            {
                var shown = IsoView.ToScreen(new Vector2(point.x, point.z), point.y);
                Assert.That((shown - screen).magnitude, Is.LessThan(Tolerance));
            }
        }

        [Test]
        public void WallOf_FootSeenEdgeOn_StillHasAWidth()
        {
            PaintedQuad.WallOf(new[] { Vector2.zero, IsoView.PlaneAway }, out var from, out var to);

            Assert.That(IsoView.ToScreen(to - from).x, Is.GreaterThan(0.5f));
        }

        [Test]
        public void IsShown_FramesOfOneItem_AreShownOneAtATime()
        {
            var first = new PaintedPiece { Frame = 0, FrameCount = 3, FrameSeconds = 3f };
            var last = new PaintedPiece { Frame = 2, FrameCount = 3, FrameSeconds = 3f };

            Assert.That(PaintedMotion.IsShown(first, 5.5f, true, true), Is.False);
            Assert.That(PaintedMotion.IsShown(last, 5.5f, true, true), Is.True);
            Assert.That(PaintedMotion.IsShown(first, 5.5f, false, true), Is.True);
            Assert.That(PaintedMotion.IsShown(last, 5.5f, false, true), Is.False);
        }

        [Test]
        public void IsShown_BlinkingLamp_GoesDarkOnlyWhenAllowed()
        {
            var lamp = new PaintedPiece { FrameCount = 1, BlinkSeconds = 4f };

            Assert.That(PaintedMotion.IsShown(lamp, 0.5f, true, true), Is.True);
            Assert.That(PaintedMotion.IsShown(lamp, 2f, true, true), Is.False);
            Assert.That(PaintedMotion.IsShown(lamp, 2f, true, false), Is.True);
        }

        [Test]
        public void IsAmongNearest_MoreThanTheLimit_KeepsTheNearest()
        {
            var distances = new List<float> { 9f, 1f, 1f, 2f, 3f, 4f, 5f, float.PositiveInfinity };

            Assert.That(PaintedMotion.IsAmongNearest(distances, 0), Is.False);
            Assert.That(PaintedMotion.IsAmongNearest(distances, 6), Is.True);
            Assert.That(PaintedMotion.IsAmongNearest(distances, 7), Is.False);
        }

        [Test]
        public void Depth_SquareArea_IsPositiveInsideOnly()
        {
            var square = new[] { Vector2.zero, new Vector2(10f, 0f), new Vector2(10f, 10f), new Vector2(0f, 10f) };

            Assert.That(PaintedArea.Depth(square, new Vector2(3f, 5f)), Is.EqualTo(3f).Within(Tolerance));
            Assert.That(PaintedArea.Depth(square, new Vector2(-6f, 5f)), Is.EqualTo(-6f).Within(Tolerance));
        }

        [Test]
        public void IsShown_WallBetweenTwoRooms_ShowsTheSideOneStandsOn()
        {
            var rooms = new PaintedRooms { Here = "C2" };
            var wall = new PaintedPiece { Show = PaintedShow.Own, SharedWith = "C5" };
            var back = new PaintedPiece { Show = PaintedShow.Shared, SharedWith = "C2" };

            Assert.That(rooms.IsShown("C2", wall), Is.True);
            Assert.That(rooms.IsShown("C5", back), Is.False);
            rooms.Here = "C5";
            Assert.That(rooms.IsShown("C2", wall), Is.False);
            Assert.That(rooms.IsShown("C5", back), Is.True);
        }

        [Test]
        public void IsShown_RoomBehindAClosedDoor_IsHiddenAndTheDoorShows()
        {
            var rooms = new PaintedRooms { Here = "C1" };
            var floor = new PaintedPiece();
            var door = new PaintedPiece { Show = PaintedShow.Own, SharedWith = "C5", DoorId = "D1" };

            Assert.That(rooms.IsShown("C2", door), Is.False);
            rooms.Close("D1", new[] { "C5" });
            Assert.That(rooms.IsShown("C5", floor), Is.False);
            Assert.That(rooms.IsShown("C2", door), Is.True);
        }
    }
}
