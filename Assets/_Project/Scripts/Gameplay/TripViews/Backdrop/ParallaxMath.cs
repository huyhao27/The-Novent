using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// The camera never tilts or zooms, so depth is shown by moving background slower than the map.
    /// </summary>
    public static class ParallaxMath
    {
        /// <summary>Point of a layer that is in the middle of the screen.</summary>
        public static Vector2 LayerFocus(Vector2 focus, float parallax)
        {
            return focus * parallax;
        }

        /// <summary>Plane point where a piece of a layer shows on screen.</summary>
        public static Vector2 ToPlane(Vector2 layerPoint, Vector2 focus, float parallax)
        {
            return layerPoint + focus * (1f - parallax);
        }

        /// <summary>Like ToPlane for a thing with a place on the map: exactly there when the camera looks at it.</summary>
        public static Vector2 Anchored(Vector2 place, Vector2 focus, float parallax)
        {
            return place + (focus - place) * (1f - parallax);
        }

        /// <summary>World place showing at a plane point's spot on screen, at a height and pushed behind everything nearer.</summary>
        public static Vector3 Behind(Vector2 plane, float height, float pushBack)
        {
            var under = IsoView.UnderHeight(plane, height);
            return IsoView.PushBack(new Vector3(under.x, height, under.y), pushBack);
        }
    }
}
