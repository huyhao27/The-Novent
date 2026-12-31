using UnityEngine;

namespace Novent.UI.Hud
{
    public static class GuidancePlacement
    {
        public const float HoldSeconds = 0.25f;

        // Desktop web 164 uses 1.6 reference pixels for each pixel of the 750x260 design.
        private const float DesignScale = 1.6f;
        private const float NearRadius = 44f;
        private const int AngleSteps = 8;

        public static bool IsVisible(Rect viewport, Vector2 point)
        {
            return point.x >= viewport.xMin && point.x <= viewport.xMax
                && point.y >= viewport.yMin && point.y <= viewport.yMax;
        }

        public static bool IsObscured(Rect rect, Vector2 point)
        {
            return point.x > rect.xMin && point.x < rect.xMax && point.y > rect.yMin && point.y < rect.yMax;
        }

        public static bool ShowTargetArrow(float secondsSinceHidden)
        {
            return secondsSinceHidden >= 0f && secondsSinceHidden < HoldSeconds;
        }

        public static Quaternion Rotation(Vector2 direction)
        {
            return Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        public static Vector2 Place(RectTransform area, Vector2 origin, Vector2 direction, float radius, float size,
            RectTransform[] obstacles, RectTransform returnMarker = null, RectTransform prompt = null)
        {
            var viewport = area.rect;
            var inset = new Vector2(32f, 8f) * DesignScale;
            var safe = Rect.MinMaxRect(viewport.xMin + inset.x, viewport.yMin + inset.y,
                viewport.xMax - inset.x, viewport.yMax - inset.y);
            var angle = Mathf.Atan2(direction.y, direction.x);
            var width = size * DesignScale;
            for (var pass = 0; pass < 2; pass++)
            {
                var min = pass == 0 ? Mathf.Min(radius, NearRadius) : 72f;
                var max = pass == 0 ? radius : 130f;
                for (var i = 0; i <= AngleSteps * 2; i++)
                {
                    var step = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2);
                    var heading = angle + step * Mathf.PI / 12f;
                    var offset = new Vector2(Mathf.Cos(heading), Mathf.Sin(heading)) * DesignScale;
                    for (var distance = max; distance >= min; distance -= 2f)
                    {
                        var center = origin + offset * (pass == 0 ? distance : max + min - distance);
                        var card = new Rect(center - Vector2.one * (width * 0.5f), Vector2.one * width);
                        var tip = center + direction * width;
                        if (IsVisible(safe, card.min) && IsVisible(safe, card.max)
                            && !Overlaps(area, obstacles, card, tip)
                            && !Overlaps(area, returnMarker, card, tip) && !Overlaps(area, prompt, card, tip))
                        {
                            return center;
                        }
                    }
                }
            }
            return origin + direction * (NearRadius * DesignScale);
        }

        public static bool IsCovered(RectTransform area, RectTransform[] obstacles, Vector2 point)
        {
            if (obstacles != null)
            {
                foreach (var obstacle in obstacles)
                {
                    if (TryBounds(area, obstacle, out var bounds) && IsObscured(bounds, point))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool Overlaps(RectTransform area, RectTransform[] obstacles, Rect card, Vector2 tip)
        {
            if (obstacles != null)
            {
                foreach (var obstacle in obstacles)
                {
                    if (Overlaps(area, obstacle, card, tip))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool Overlaps(RectTransform area, RectTransform obstacle, Rect card, Vector2 tip)
        {
            return TryBounds(area, obstacle, out var bounds) && (card.Overlaps(bounds) || IsObscured(bounds, tip));
        }

        private static bool TryBounds(RectTransform area, RectTransform obstacle, out Rect bounds)
        {
            bounds = default;
            if (obstacle == null || !obstacle.gameObject.activeInHierarchy)
            {
                return false;
            }
            var a = (Vector2)area.InverseTransformPoint(obstacle.TransformPoint(obstacle.rect.min));
            var b = (Vector2)area.InverseTransformPoint(obstacle.TransformPoint(obstacle.rect.max));
            bounds = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            return true;
        }
    }
}
