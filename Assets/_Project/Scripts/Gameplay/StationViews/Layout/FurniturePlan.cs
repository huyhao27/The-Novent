using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// One thing standing in a space, in that space's own coordinates. Only things that are always there
    /// block the walker: a repair must never put a solid on top of somebody.
    /// </summary>
    [Serializable]
    public sealed class FurniturePlan
    {
        public string Id;

        [Tooltip("The space it stands in.")]
        public string SpaceId;

        [Tooltip("Look: a colour in the palette, or an id in the visual catalog when a model replaces the block.")]
        public string Kind;

        public Vector2 Position;

        [Tooltip("Width and depth in u; for a round one x is the diameter.")]
        public Vector2 Size;

        public float Height;

        public bool IsRound;

        public FurnitureShow Show;

        public FurniturePlan()
        {
        }

        public FurniturePlan(string spaceId, string id, string kind, float x, float z, float width, float depth, float height)
        {
            SpaceId = spaceId;
            Id = id;
            Kind = kind;
            Position = new Vector2(x, z);
            Size = new Vector2(width, depth);
            Height = height;
        }

        public bool IsBlocking => Show == FurnitureShow.Always;

        public static FurniturePlan Round(string spaceId, string id, string kind, float x, float z, float diameter, float height)
        {
            return new FurniturePlan(spaceId, id, kind, x, z, diameter, diameter, height) { IsRound = true };
        }

        /// <summary>Flat wreckage people walk over.</summary>
        public static FurniturePlan Debris(string spaceId, string id, float x, float z, float width, float depth)
        {
            return new FurniturePlan(spaceId, id, FurnitureKinds.Debris, x, z, width, depth, 0.08f)
            {
                Show = FurnitureShow.WhenBroken
            };
        }
    }
}
