using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Turns markers to the fixed camera and puts them where nothing can cover them.</summary>
    public static class MarkerPlacement
    {
        // The view is orthographic, so a marker pulled this far towards the camera keeps its place on screen.
        private const float Lift = 15f;

        public static readonly Quaternion Rotation = Quaternion.Euler(IsoView.PitchDegrees, IsoView.YawDegrees, 0f);

        public static Vector3 InFront(Vector2 plane, float height)
        {
            return IsoView.PushBack(plane.ToWorld(height), -Lift);
        }
    }
}
