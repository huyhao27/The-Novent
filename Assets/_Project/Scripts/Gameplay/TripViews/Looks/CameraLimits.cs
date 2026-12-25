using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Where the middle of the screen may go, and how it leans towards the station at the airlock.</summary>
    public static class CameraLimits
    {
        /// <summary>Stops short of the walls of Cinder, and of the station's side of the belt.</summary>
        public static Rect Of(MapScene scene, CombatViewSettings settings)
        {
            var bounds = scene.Geometry.Bounds;
            return scene.Id == SceneIds.Cinder
                ? Rect.MinMaxRect(
                    bounds.xMin + settings.CinderInset, bounds.yMin + settings.CinderInset,
                    bounds.xMax - settings.CinderInset, bounds.yMax - settings.CinderInset)
                : Rect.MinMaxRect(
                    Mathf.Max(bounds.xMin, settings.BeltWestLimit), bounds.yMin, bounds.xMax, bounds.yMax);
        }

        /// <param name="fromAirlock">Distance from the station's airlock, u.</param>
        public static Vector2 LeanToStation(float fromAirlock, CombatViewSettings settings)
        {
            return settings.StationLean
                * Mathf.InverseLerp(settings.StationLeanEnd, settings.StationLeanFull, fromAirlock);
        }
    }
}
