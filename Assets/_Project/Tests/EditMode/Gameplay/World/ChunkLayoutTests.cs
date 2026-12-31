using Novent.Gameplay.World;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.World
{
    public class ChunkLayoutTests
    {
        private static readonly ChunkLayout.Slot s_goodSlot = new(SpawnSlotKind.Resource, new Vector3(10f, 0f, 10f), 1f);

        [Test]
        public void GateCenter_IsMiddleOfEachEdge()
        {
            Assert.That(ChunkLayout.GateCenter(ChunkSide.North), Is.EqualTo(new Vector3(20f, 0f, 24f)));
            Assert.That(ChunkLayout.GateCenter(ChunkSide.East), Is.EqualTo(new Vector3(40f, 0f, 12f)));
            Assert.That(ChunkLayout.GateCenter(ChunkSide.South), Is.EqualTo(new Vector3(20f, 0f, 0f)));
            Assert.That(ChunkLayout.GateCenter(ChunkSide.West), Is.EqualTo(new Vector3(0f, 0f, 12f)));
        }

        [TestCase(ChunkSide.North, ChunkSide.South)]
        [TestCase(ChunkSide.East, ChunkSide.West)]
        public void Opposite_PairsSides(ChunkSide side, ChunkSide expected)
        {
            Assert.That(ChunkLayout.Opposite(side), Is.EqualTo(expected));
            Assert.That(ChunkLayout.Opposite(expected), Is.EqualTo(side));
        }

        [Test]
        public void OpenChunk_WithTwoGates_IsInvalid()
        {
            var problems = ChunkLayout.Validate(ChunkKind.Open, new[] { ChunkSide.North, ChunkSide.South }, new[] { s_goodSlot });

            Assert.That(problems, Has.Count.EqualTo(1));
        }

        [Test]
        public void Corridor_WithAdjacentGates_IsInvalid()
        {
            var problems = ChunkLayout.Validate(ChunkKind.Corridor, new[] { ChunkSide.North, ChunkSide.East }, new[] { s_goodSlot });

            Assert.That(problems, Has.Some.Contains("opposite"));
        }

        [Test]
        public void Corridor_WithOppositeGates_IsValid()
        {
            Assert.That(ChunkLayout.Validate(ChunkKind.Corridor, new[] { ChunkSide.East, ChunkSide.West }, new[] { s_goodSlot }), Is.Empty);
        }

        [Test]
        public void SlotOutsideBounds_IsReported()
        {
            var outside = new ChunkLayout.Slot(SpawnSlotKind.Driftlife, new Vector3(45f, 0f, 5f), 1f);

            var problems = ChunkLayout.Validate(ChunkKind.Reward, new[] { ChunkSide.West }, new[] { outside });

            Assert.That(problems, Has.Some.Contains("outside"));
        }

        [Test]
        public void ZeroWeight_IsReported()
        {
            var weightless = new ChunkLayout.Slot(SpawnSlotKind.Resource, new Vector3(5f, 0f, 5f), 0f);

            Assert.That(ChunkLayout.Validate(ChunkKind.Reward, new[] { ChunkSide.West }, new[] { weightless }), Has.Some.Contains("weight"));
        }

        [Test]
        public void RareSlot_OutsideRewardChunk_IsReported()
        {
            var rare = new ChunkLayout.Slot(SpawnSlotKind.RareResource, new Vector3(5f, 0f, 5f), 1f);
            var open = new[] { ChunkSide.North, ChunkSide.East, ChunkSide.South };

            Assert.That(ChunkLayout.Validate(ChunkKind.Open, open, new[] { rare }), Has.Some.Contains("Reward"));
        }
    }
}
