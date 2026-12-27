using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Attacks from the edge of the screen, which a closer view would hide.</summary>
    public static class CaptureThreat
    {
        // Shares of half the screen, from its middle.
        private const float Inner = 0.6f;
        private const float Outer = 1.4f;

        /// <param name="heldId">The creature in the beam does not count.</param>
        public static bool IsNear(IReadOnlyList<ICreature> creatures, string heldId, Vector2 focus, Vector2 halfView)
        {
            for (var i = 0; i < creatures.Count; i++)
            {
                if (creatures[i].Attack != null && creatures[i].Id != heldId && IsAtEdge(creatures[i].Position - focus, halfView))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsAtEdge(Vector2 offset, Vector2 halfView)
        {
            var spot = IsoView.ToScreen(offset);
            var reach = Mathf.Max(Mathf.Abs(spot.x) / halfView.x, Mathf.Abs(spot.y) / halfView.y);
            return reach > Inner && reach < Outer;
        }
    }
}
