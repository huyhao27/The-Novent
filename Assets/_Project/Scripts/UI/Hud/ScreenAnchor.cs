using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>Places HUD elements over things in the world.</summary>
    public static class ScreenAnchor
    {
        /// <summary>Position inside the area's own coordinates; false when no camera shows the point.</summary>
        public static bool TryProject(RectTransform area, Vector2 plane, float height, out Vector2 local)
        {
            local = default;
            var camera = Camera.main;
            if (camera == null)
            {
                return false;
            }
            var screen = camera.WorldToScreenPoint(plane.ToWorld(height));
            // Overlay canvases take no camera here.
            return screen.z > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, null, out local);
        }

        /// <summary>
        /// Pulls a point outside the area back to its border along the line from the centre.
        /// Returns false, and leaves the point alone, when it was inside already.
        /// </summary>
        public static bool TryClampToEdge(Rect area, float margin, ref Vector2 point, out float angleDegrees)
        {
            var center = area.center;
            var offset = point - center;
            angleDegrees = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            var half = new Vector2(Mathf.Max(1f, area.width * 0.5f - margin), Mathf.Max(1f, area.height * 0.5f - margin));
            var overshoot = Mathf.Max(Mathf.Abs(offset.x) / half.x, Mathf.Abs(offset.y) / half.y);
            if (overshoot <= 1f)
            {
                return false;
            }
            point = center + offset / overshoot;
            return true;
        }

        /// <summary>Slides a point along its border, towards the middle of that border, until it is clear of the taken ones.</summary>
        public static Vector2 KeepApart(Rect area, float margin, float gap, IReadOnlyList<Vector2> taken, Vector2 point)
        {
            var center = area.center;
            var isOnSide = Mathf.Abs(point.x - center.x) >= area.width * 0.5f - margin - 0.5f;
            var step = isOnSide
                ? new Vector2(0f, point.y > center.y ? -gap : gap)
                : new Vector2(point.x > center.x ? -gap : gap, 0f);
            for (var tries = 0; tries < taken.Count && IsNearAny(taken, point, gap); tries++)
            {
                point += step;
            }
            return point;
        }

        private static bool IsNearAny(IReadOnlyList<Vector2> taken, Vector2 point, float gap)
        {
            for (var i = 0; i < taken.Count; i++)
            {
                if (Vector2.Distance(taken[i], point) < gap - 0.5f)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Keeps a whole element inside the area.</summary>
        public static Vector2 KeepInside(Rect area, Vector2 size, Vector2 pivot, Vector2 point)
        {
            return new Vector2(
                Mathf.Clamp(point.x, area.xMin + size.x * pivot.x, Mathf.Max(area.xMin, area.xMax - size.x * (1f - pivot.x))),
                Mathf.Clamp(point.y, area.yMin + size.y * pivot.y, Mathf.Max(area.yMin, area.yMax - size.y * (1f - pivot.y))));
        }
    }
}
