using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>
    /// Plane to map pixels, turned like the camera so "up" on the map is up on the screen.
    /// </summary>
    public readonly struct MapProjection
    {
        public MapProjection(float pixelsPerUnit)
        {
            PixelsPerUnit = pixelsPerUnit;
        }

        public float PixelsPerUnit { get; }

        public Vector2 ToMap(Vector2 plane)
        {
            return IsoView.ToScreen(plane) * PixelsPerUnit;
        }

        /// <summary>Angle on the map of a direction on the plane, counter-clockwise from the right.</summary>
        public float AngleOf(Vector2 direction)
        {
            var onMap = IsoView.ToScreen(direction);
            return Mathf.Atan2(onMap.y, onMap.x) * Mathf.Rad2Deg;
        }

        /// <summary>The scale at which the whole scene fits, and the plane-independent map position of its middle.</summary>
        public static MapProjection Fit(MapScene scene, Vector2 size, out Vector2 center)
        {
            var bounds = BoundsOf(scene);
            center = bounds.center;
            var scale = Mathf.Min(size.x / Mathf.Max(1f, bounds.width), size.y / Mathf.Max(1f, bounds.height));
            center *= scale;
            return new MapProjection(scale);
        }

        private static Rect BoundsOf(MapScene scene)
        {
            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            if (scene.Outline.Count > 0)
            {
                Grow(scene.Outline, ref min, ref max);
            }
            else
            {
                var limits = scene.Geometry.Bounds;
                Grow(new[] { limits.min, limits.max, new Vector2(limits.xMin, limits.yMax), new Vector2(limits.xMax, limits.yMin) },
                    ref min, ref max);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void Grow(IReadOnlyList<Vector2> points, ref Vector2 min, ref Vector2 max)
        {
            foreach (var point in points)
            {
                var onMap = IsoView.ToScreen(point);
                min = Vector2.Min(min, onMap);
                max = Vector2.Max(max, onMap);
            }
        }
    }
}
