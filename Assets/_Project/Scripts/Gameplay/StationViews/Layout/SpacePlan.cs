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
    }
}
