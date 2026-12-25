using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A door is two leaves that slide apart along its long side.</summary>
    public static class DoorLeaves
    {
        /// <summary>Along the long side, length 1.</summary>
        public static Vector2 Axis(MapSolid door)
        {
            var angle = door.RotationDegrees * Mathf.Deg2Rad;
            var along = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            return door.Size.x >= door.Size.y ? along : new Vector2(-along.y, along.x);
        }

        /// <summary>From the middle to the edge, u.</summary>
        public static float Reach(MapSolid door)
        {
            return Mathf.Max(door.Size.x, door.Size.y) / 2f;
        }

        /// <param name="side">-1 or 1.</param>
        public static MapSolid Leaf(MapSolid door, int side)
        {
            var size = door.Size.x >= door.Size.y ? new Vector2(door.Size.x / 2f, door.Size.y) : new Vector2(door.Size.x, door.Size.y / 2f);
            return MapSolid.Box(door.Id, door.Kind, door.Center + Axis(door) * (side * Reach(door) / 2f), size, door.RotationDegrees, door.Height);
        }
    }
}
