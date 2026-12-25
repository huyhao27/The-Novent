using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// One walkable floor: a room, the hub or a corridor. Openings are not listed anywhere: a wall is
    /// left out wherever another floor continues, so moving a floor moves its doors too.
    /// </summary>
    [Serializable]
    public sealed class SpacePlan
    {
        [Tooltip("Room id (KH01…, ENG1), or any unique name for the hub and corridors.")]
        public string Id;

        [Tooltip("Middle on the play plane in u: x = world X, y = world Z.")]
        public Vector2 Center;

        public Vector2 Size;

        [Tooltip("Length in u cut off each corner along both sides; 0 = square corners.")]
        public float Chamfer;

        [Tooltip("Turn in degrees, x towards z.")]
        public float RotationDegrees;

        [Tooltip("Corners on the play plane, counter-clockwise, for a floor that is no box. Used instead of Size, Chamfer and turn.")]
        public Vector2[] Corners;

        [Tooltip("Replaces this space's gray-box, furniture included. Its pivot goes to Center. An IVisualStateReceiver on it hears 'broken' and 'repaired'. Walking still follows this layout.")]
        public GameObject Prefab;

        public SpacePlan()
        {
        }

        public SpacePlan(string id, float x, float z, float width, float depth, float chamfer = 0f, float rotationDegrees = 0f)
        {
            Id = id;
            Center = new Vector2(x, z);
            Size = new Vector2(width, depth);
            Chamfer = chamfer;
            RotationDegrees = rotationDegrees;
        }

        /// <param name="cornerShare">Part of the shorter side cut off each corner.</param>
        public static SpacePlan Between(string id, float minX, float minZ, float maxX, float maxZ, float cornerShare = 0f)
        {
            var size = new Vector2(maxX - minX, maxZ - minZ);
            return new SpacePlan(id, (minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f, size.x, size.y, Mathf.Min(size.x, size.y) * cornerShare);
        }

        public static SpacePlan Of(string id, params Vector2[] corners)
        {
            var middle = Vector2.zero;
            foreach (var corner in corners)
            {
                middle += corner / corners.Length;
            }
            return new SpacePlan(id, middle.x, middle.y, 0f, 0f) { Corners = corners };
        }
    }
}
