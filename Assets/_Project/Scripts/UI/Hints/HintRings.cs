using Novent.Gameplay.Shared.Map;
using Novent.UI.Hud;
using UnityEngine;

namespace Novent.UI.Hints
{
    /// <summary>The two spots of the first flight lesson, in the first free direction from the airlock.</summary>
    public static class HintRings
    {
        private const float NearDistance = 12f;
        private const float FarDistance = 19f;
        private const float FreeRadius = 1.8f;
        private const float StepDegrees = 15f;
        private const int MaxSteps = 4;

        public static bool TryFind(MapScene scene, out Vector2 near, out Vector2 far)
        {
            for (var step = 0; step <= MaxSteps * 2; step++)
            {
                // 0, +15, -15, +30, -30…
                var side = step % 2 == 1 ? 1f : -1f;
                var angle = side * ((step + 1) / 2) * StepDegrees * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                near = scene.Spawn + direction * NearDistance;
                far = scene.Spawn + direction * FarDistance;
                if (IsOpen(scene, near) && IsOpen(scene, far))
                {
                    return true;
                }
            }
            near = far = default;
            return false;
        }

        private static bool IsOpen(MapScene scene, Vector2 point)
        {
            return scene.Geometry.IsFree(point, FreeRadius)
                && (scene.Outline.Count == 0 || ZonePart.Contains(scene.Outline, point));
        }
    }
}
