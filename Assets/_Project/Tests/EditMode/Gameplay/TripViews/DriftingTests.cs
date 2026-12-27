using System.Collections.Generic;
using NUnit.Framework;
using Novent.Gameplay.TripViews;
using Novent.Tests.Gameplay.Content;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class DriftingTests
    {
        private const uint Seed = 4711;
        private static readonly Vector2 s_focus = new Vector2(120f, 30f);

        private readonly List<DriftingPiece> _pieces = new();
        private readonly List<DriftingPiece> _others = new();
        private LayerTable _layers;
        private LayerNumbers _layer;
        private LayerCoverage _areas;

        [OneTimeSetUp]
        public void SetUp()
        {
            _layers = new LayerTable(ProjectContent.Read("Maps", "BeltAndCinder.json")["BeltAndCinder"]);
            _layer = _layers.Of("L2");
            _areas = _layers.CoverageOf("L2");
        }

        [Test]
        public void Collect_SameSeed_PutsThePiecesInTheSamePlaces()
        {
            Collect(_pieces, Seed, s_focus, 12f, false);
            Collect(_others, Seed, s_focus, 12f, false);

            Assert.That(_pieces, Is.Not.Empty);
            Assert.That(_others, Is.EqualTo(_pieces));
            Collect(_others, Seed + 1, s_focus, 12f, false);
            Assert.That(_others, Is.Not.EqualTo(_pieces));
        }

        [Test]
        public void Collect_ReducedMotion_NothingMoves()
        {
            Collect(_pieces, Seed, s_focus, 0f, true);
            Collect(_others, Seed, s_focus, 50f, true);

            Assert.That(_others, Is.EqualTo(_pieces));
        }

        [Test]
        public void Collect_NoShare_IsEmpty()
        {
            DriftingField.Collect(_pieces, _layer, _areas, Seed, s_focus, 0f, false, 0f);

            Assert.That(_pieces, Is.Empty);
        }

        [Test]
        public void Collect_AnyPlace_KeepsOnePieceASquareWithinTheLayer()
        {
            var cells = new HashSet<Vector2Int>();
            Collect(_pieces, Seed, s_focus, 3f, false);

            foreach (var piece in _pieces)
            {
                Assert.That(cells.Add(piece.Cell), Is.True);
                Assert.That(piece.Height, Is.InRange(Mathf.Min(_layer.MinHeight, _layer.MaxHeight), Mathf.Max(_layer.MinHeight, _layer.MaxHeight)));
            }
        }

        [Test]
        public void Under_FloorDebrisAndHull_TheNearestCatchesTheShadow()
        {
            var numbers = _layers.Shadow;
            var place = new Vector2(100f, 20f);
            var piece = new DriftingPiece { Position = numbers.SpotUnder(place, 1f), Height = -1f, Radius = 1f, Cell = Vector2Int.one };
            var pieces = new List<DriftingPiece> { piece };
            var none = new List<DriftingPiece>();

            Assert.That(ShadowReceiver.Under(place, numbers, pieces, Gaps(true, true)).Kind, Is.EqualTo(ReceiverKind.Floor));
            Assert.That(ShadowReceiver.Under(place, numbers, pieces, Gaps(false, true)).Kind, Is.EqualTo(ReceiverKind.Debris));
            Assert.That(ShadowReceiver.Under(place, numbers, none, Gaps(false, true)).Kind, Is.EqualTo(ReceiverKind.Hull));
            Assert.That(ShadowReceiver.Under(place, numbers, none, Gaps(false, false)).Kind, Is.EqualTo(ReceiverKind.None));
        }

        [Test]
        public void Step_ReceiverChanges_FadesFromOneToTheOther()
        {
            var blend = new ReceiverBlend();
            blend.Step(new ShadowReceiver(ReceiverKind.Floor, ShadowReceiver.FloorDepth), 0.02f, 0.2f);
            Assert.That(blend.NowWeight, Is.EqualTo(1f));

            blend.Step(new ShadowReceiver(ReceiverKind.Hull, ShadowReceiver.HullDepth), 0.05f, 0.2f);
            Assert.That(blend.Before.Kind, Is.EqualTo(ReceiverKind.Floor));
            Assert.That(blend.NowWeight, Is.EqualTo(0.25f).Within(1e-4f));
            blend.Step(blend.Now, 1f, 0.2f);

            Assert.That(blend.BeforeWeight, Is.EqualTo(0f));
        }

        [Test]
        public void Gaps_MeasuredBelt_HasAFloorInTheKeelAndHullsUnderOpenSpace()
        {
            var gaps = new BeltGaps();
            var open = new Vector2(120f, 30f);

            Assert.That(gaps.HasFloor(new Vector2(230f, 34f)), Is.True);
            Assert.That(gaps.HasFloor(open), Is.False);
            Assert.That(gaps.HasHull(open, ShadowReceiver.HullDepth), Is.True);
        }

        private void Collect(List<DriftingPiece> into, uint seed, Vector2 focus, float time, bool isStill)
        {
            DriftingField.Collect(into, _layer, _areas, seed, focus, time, isStill, 1f);
        }

        private static BeltGaps Gaps(bool hasFloor, bool hasHull)
        {
            return new BeltGaps(Bits(hasFloor), Bits(hasHull));
        }

        private static byte[] Bits(bool isSet)
        {
            var bits = new byte[(BeltGapData.Columns * BeltGapData.Rows + 7) / 8];
            for (var i = 0; i < bits.Length; i++)
            {
                bits[i] = isSet ? byte.MaxValue : (byte)0;
            }

            return bits;
        }
    }
}
