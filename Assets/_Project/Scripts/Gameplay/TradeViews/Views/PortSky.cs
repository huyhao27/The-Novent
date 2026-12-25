using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>The space the docks open to: a dark sky with slowly drifting stars.</summary>
    public static class PortSky
    {
        // Behind every solid; an orthographic view does not show the distance.
        private const float BehindAll = 30f;

        private const int Stars = 110;

        public static void Draw(ShapeBatch batch, in ViewWindow window, float time, PortViewsSettings settings)
        {
            var center = IsoView.PushBack(window.Focus.ToWorld(), BehindAll);
            var half = window.HalfView + Vector2.one;
            batch.AddSheet(center, half, settings.Sky, settings.SkyLow);
            for (var i = 0; i < Stars; i++)
            {
                var size = StableHash.Share(i, 0, 1);
                var x = Mathf.Repeat(StableHash.Share(i, 0, 2) + time * settings.StarLook.y * (0.5f + size) / (half.x * 2f), 1f);
                var y = StableHash.Share(i, 0, 3);
                var color = settings.Star;
                color.a *= 0.3f + 0.7f * size;
                batch.AddSquare(
                    center + IsoView.Right * Mathf.Lerp(-half.x, half.x, x) + IsoView.Up * Mathf.Lerp(-half.y, half.y, y),
                    settings.StarLook.x * (0.4f + 0.6f * size), color);
            }
        }
    }
}
