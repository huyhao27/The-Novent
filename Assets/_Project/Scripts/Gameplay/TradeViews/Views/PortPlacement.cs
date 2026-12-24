using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Puts pictures nearer to the camera without moving them on screen.</summary>
    public static class PortPlacement
    {
        // Nearer than anything standing in the room.
        private const float CardLift = 14f;

        /// <param name="nearer">Distance towards the camera in u.</param>
        public static void Place(ISpriteView view, Vector2 plane, float height, float nearer)
        {
            var point = IsoView.PushBack(plane.ToWorld(height), -nearer);
            view.SetPosition(point.ToPlane(), point.y);
        }

        /// <param name="at">x = height, y = shift to the right on screen.</param>
        public static void PlaceCard(ISpriteView view, Vector2 plane, Vector2 at)
        {
            Place(view, Beside(plane, at.y), at.x, CardLift);
        }

        public static Vector2 Beside(Vector2 plane, float right)
        {
            return plane + IsoView.PlaneRight * right;
        }
    }
}
