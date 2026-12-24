using UnityEngine;

namespace Novent.Gameplay.Shared.Common
{
    /// <summary>The game plane is world XZ; rules use Vector2 with x = world X and y = world Z.</summary>
    public static class PlaneExtensions
    {
        public static Vector3 ToWorld(this Vector2 plane, float height = 0f)
        {
            return new Vector3(plane.x, height, plane.y);
        }

        public static Vector2 ToPlane(this Vector3 world)
        {
            return new Vector2(world.x, world.z);
        }
    }
}
