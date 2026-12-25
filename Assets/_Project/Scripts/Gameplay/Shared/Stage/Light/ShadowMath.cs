using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Where shadows fall. Convex, so a foot swept along its shadow is again one outline.</summary>
    public static class ShadowMath
    {
        public const int RoundCorners = 8;

        private const float LongestByLamp = 3.8f;
        // The sun stands high.
        private const float LongestBySun = 2.2f;

        private static readonly Comparison<Vector2> s_leftToRight = (a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y);

        public static float SunLength(in ShadowCaster caster, float perHeight)
        {
            return Mathf.Min(LongestBySun, Length(caster, perHeight));
        }

        /// <summary>Longer and weaker the further the thing is from the lamp.</summary>
        /// <returns>False out of the lamp's reach.</returns>
        public static bool TryByLamp(in ShadowCaster caster, Vector2 lamp, float reach, float strength, float perHeight,
            out Vector2 way, out float dark)
        {
            var offset = caster.Position - lamp;
            var distance = offset.magnitude;
            var share = distance / reach;
            way = Vector2.zero;
            dark = 0f;
            if (share >= 1f || distance < 0.001f)
            {
                return false;
            }

            way = offset / distance * (Length(caster, perHeight) * (0.6f + 0.6f * share));
            dark = strength * (1f - share * share);
            return dark > 0f;
        }

        /// <summary>Fills the list with the corners of the foot, moved out from its middle.</summary>
        public static void Foot(in ShadowCaster caster, float grow, List<Vector2> into)
        {
            into.Clear();
            if (caster.Foot == null)
            {
                for (var i = 0; i < RoundCorners; i++)
                {
                    var angle = i * Mathf.PI * 2f / RoundCorners;
                    into.Add(caster.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (caster.Radius + grow));
                }

                return;
            }

            foreach (var corner in caster.Foot)
            {
                into.Add(corner + (corner - caster.Position).normalized * grow);
            }
        }

        /// <summary>Fills the hull with the outline of the points together with the same points moved.</summary>
        public static void Sweep(List<Vector2> foot, Vector2 way, List<Vector2> scratch, List<Vector2> hull)
        {
            scratch.Clear();
            foreach (var corner in foot)
            {
                scratch.Add(corner);
                scratch.Add(corner + way);
            }

            scratch.Sort(s_leftToRight);
            hull.Clear();
            for (var i = 0; i < scratch.Count; i++)
            {
                Append(hull, 0, scratch[i]);
            }

            var turn = hull.Count - 1;
            for (var i = scratch.Count - 2; i >= 0; i--)
            {
                Append(hull, turn, scratch[i]);
            }

            hull.RemoveAt(hull.Count - 1);
        }

        private static void Append(List<Vector2> hull, int start, Vector2 point)
        {
            while (hull.Count - start > 1)
            {
                var last = hull[hull.Count - 1];
                var before = hull[hull.Count - 2];
                if ((last.x - before.x) * (point.y - before.y) - (last.y - before.y) * (point.x - before.x) > 0f)
                {
                    break;
                }

                hull.RemoveAt(hull.Count - 1);
            }

            hull.Add(point);
        }

        private static float Length(in ShadowCaster caster, float perHeight)
        {
            return caster.IsPerson ? 1f : Mathf.Min(LongestByLamp, perHeight * caster.Height);
        }
    }
}
