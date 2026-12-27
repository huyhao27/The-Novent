using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The thing below a place that catches its shadow.</summary>
    public readonly struct ShadowReceiver : IEquatable<ShadowReceiver>
    {
        /// <summary>u below the play plane.</summary>
        public const float FloorDepth = 0.25f;

        public const float HullDepth = 2.5f;

        public ShadowReceiver(ReceiverKind kind, float depth, Vector2Int cell = default)
        {
            Kind = kind;
            Depth = depth;
            Cell = cell;
        }

        public ReceiverKind Kind { get; }

        public float Depth { get; }

        /// <summary>Of a drifting piece.</summary>
        public Vector2Int Cell { get; }

        /// <summary>The floor first, then the nearest piece drifting below, then the hull.</summary>
        public static ShadowReceiver Under(
            Vector2 place, in DropShadowNumbers numbers, IReadOnlyList<DriftingPiece> pieces, BeltGaps gaps)
        {
            if (gaps.HasFloor(numbers.SpotUnder(place, FloorDepth)))
            {
                return new ShadowReceiver(ReceiverKind.Floor, FloorDepth);
            }

            var best = default(ShadowReceiver);
            for (var i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                var depth = -piece.Height;
                if (numbers.Reaches(depth) && (best.Kind == ReceiverKind.None || depth < best.Depth) &&
                    (numbers.SpotUnder(place, depth) - piece.Position).sqrMagnitude < piece.Radius * piece.Radius)
                {
                    best = new ShadowReceiver(ReceiverKind.Debris, depth, piece.Cell);
                }
            }

            return best.Kind == ReceiverKind.None && gaps.HasHull(numbers.SpotUnder(place, HullDepth), HullDepth)
                ? new ShadowReceiver(ReceiverKind.Hull, HullDepth)
                : best;
        }

        /// <summary>The same thing, even if it moved.</summary>
        public bool Equals(ShadowReceiver other)
        {
            return Kind == other.Kind && Cell == other.Cell;
        }

        public override bool Equals(object other)
        {
            return other is ShadowReceiver receiver && Equals(receiver);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine((int)Kind, Cell);
        }
    }
}
