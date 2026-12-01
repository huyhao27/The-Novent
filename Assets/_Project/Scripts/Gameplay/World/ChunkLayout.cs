using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.World
{
    /// <summary>
    /// The chunk format rules from GDD II.3, independent of Unity objects so they can be tested and
    /// reused by the map generator: size, gate positions, minimum open gates per kind, slot checks.
    /// A chunk's origin is its south-west corner; X runs 0..Width, Z runs 0..Depth.
    /// </summary>
    public static class ChunkLayout
    {
        /// <summary>GDD II.3: "Mảnh rộng 40 u".</summary>
        public const float Width = 40f;

        /// <summary>GDD II.3: "cao 24 u" — depth on the map plane under the 45° camera.</summary>
        public const float Depth = 24f;

        /// <summary>GDD II.3: "một cổng mở rộng 8 u ở giữa cạnh".</summary>
        public const float GateWidth = 8f;

        public readonly struct Slot
        {
            public Slot(SpawnSlotKind kind, Vector3 localPosition, float weight)
            {
                Kind = kind;
                LocalPosition = localPosition;
                Weight = weight;
            }

            public SpawnSlotKind Kind { get; }

            public Vector3 LocalPosition { get; }

            public float Weight { get; }
        }

        /// <summary>Centre of a gate in chunk-local space.</summary>
        public static Vector3 GateCenter(ChunkSide side)
        {
            return side switch
            {
                ChunkSide.North => new Vector3(Width / 2f, 0f, Depth),
                ChunkSide.East => new Vector3(Width, 0f, Depth / 2f),
                ChunkSide.South => new Vector3(Width / 2f, 0f, 0f),
                _ => new Vector3(0f, 0f, Depth / 2f)
            };
        }

        public static ChunkSide Opposite(ChunkSide side)
        {
            return (ChunkSide)(((int)side + 2) % 4);
        }

        /// <summary>GDD II.3 table "Cổng mở tối thiểu".</summary>
        public static int MinOpenGates(ChunkKind kind)
        {
            return kind switch
            {
                ChunkKind.Open => 3,
                ChunkKind.Reward => 1,
                _ => 2
            };
        }

        public static bool IsInside(Vector3 localPosition)
        {
            return localPosition.x >= 0f && localPosition.x <= Width && localPosition.z >= 0f && localPosition.z <= Depth;
        }

        /// <summary>Problems that make the chunk unusable by the generator; empty when valid.</summary>
        public static List<string> Validate(ChunkKind kind, IReadOnlyCollection<ChunkSide> openGates, IReadOnlyList<Slot> slots)
        {
            var problems = new List<string>();
            if (openGates.Count < MinOpenGates(kind))
            {
                problems.Add($"{kind} needs at least {MinOpenGates(kind)} open gates, has {openGates.Count}.");
            }
            if (kind == ChunkKind.Corridor && !HasOppositePair(openGates))
            {
                problems.Add("Corridor needs two open gates on opposite sides.");
            }
            for (var i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                if (!IsInside(slot.LocalPosition))
                {
                    problems.Add($"Slot {i} ({slot.Kind}) at {slot.LocalPosition} is outside the {Width}×{Depth} chunk.");
                }
                if (slot.Weight <= 0f)
                {
                    problems.Add($"Slot {i} ({slot.Kind}) has weight {slot.Weight}; weights must be above 0.");
                }
                if (slot.Kind == SpawnSlotKind.RareResource && kind != ChunkKind.Reward)
                {
                    problems.Add($"Slot {i}: rare resource slots belong in Reward chunks only.");
                }
            }
            return problems;
        }

        private static bool HasOppositePair(IReadOnlyCollection<ChunkSide> openGates)
        {
            foreach (var side in openGates)
            {
                foreach (var other in openGates)
                {
                    if (other == Opposite(side))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
