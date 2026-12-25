using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// One thing standing in a space, on the play plane like the floors. Only things that are always there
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

        [Tooltip("Its middle on the play plane, u.")]
        public Vector2 Position;

        [Tooltip("Width and depth in u; for a round one x is the diameter.")]
        public Vector2 Size;

        [Tooltip("Turn in degrees, x towards z.")]
        public float RotationDegrees;

        public float Height;

        public bool IsRound;

        [Tooltip("Light and low enough to walk over.")]
        public bool IsPassable;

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

        public bool IsBlocking => Show == FurnitureShow.Always && !IsPassable;

        public static FurniturePlan Between(string spaceId, string id, string kind, float minX, float minZ, float maxX, float maxZ,
            float height)
        {
            return new FurniturePlan(spaceId, id, kind, (minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f, maxX - minX, maxZ - minZ, height);
        }

        public static FurniturePlan Stool(string spaceId, string id, float x, float z, float width, float height, FurnitureShow show)
        {
            return new FurniturePlan(spaceId, id, FurnitureKinds.Stool, x, z, width, width, height) { IsPassable = true, Show = show };
        }

        public static FurniturePlan Gate(string spaceId, string id, float x, float z, float rotationDegrees)
        {
            return new FurniturePlan(spaceId, id, FurnitureKinds.DockGate, x, z, 2.2f, 0.4f, 1.4f) { RotationDegrees = rotationDegrees };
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
