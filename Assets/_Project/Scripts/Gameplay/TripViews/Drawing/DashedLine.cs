using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Dashes along a path, running on round its corners.</summary>
    public static class DashedLine
    {
        /// <param name="dash">Length of a dash and of the gap after it, u.</param>
        public static void Add(ShapeBatch batch, Vector3[] points, int count, bool isClosed, Vector2 dash, float width, Color color)
        {
            var period = dash.x + dash.y;
            if (dash.x <= 0f || period <= 0f)
            {
                return;
            }

            // How far into the current dash and gap the path is.
            var done = 0f;
            var segments = isClosed ? count : count - 1;
            for (var i = 0; i < segments; i++)
            {
                var from = points[i];
                var to = points[(i + 1) % count];
                var length = (to - from).magnitude;
                var way = length > 0f ? (to - from) / length : Vector3.zero;
                var at = 0f;
                while (at < length)
                {
                    var isDash = done < dash.x;
                    var step = Mathf.Min(length - at, (isDash ? dash.x : period) - done);
                    if (isDash)
                    {
                        batch.AddTopLine(from + way * at, from + way * (at + step), width, color);
                    }

                    at += step;
                    done += step;
                    if (period - done < 1e-4f)
                    {
                        done = 0f;
                    }
                }
            }
        }
    }
}
