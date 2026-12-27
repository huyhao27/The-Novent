using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// Where a tool picture sits and how it is turned. The pictures point to screen left and a little
    /// down, held by their middle.
    /// </summary>
    public readonly struct ToolHold
    {
        private const float AwayShare = 0.3f;

        /// <param name="level">0 = hanging as drawn, 1 = brought up level.</param>
        public ToolHold(Vector2 feet, Vector2 aim, string toolId, float level, CharacterSettings settings)
        {
            aim = aim.sqrMagnitude > 0f ? aim.normalized : Vector2.right;
            var right = new Vector2(aim.y, -aim.x);
            var hand = feet + right * settings.Hand.x + aim * settings.Hand.y;
            var way = IsoView.ToScreen(aim).normalized;
            IsFlipped = way.x > 0f;
            var angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            var droop = settings.ToolDroop;
            Tilt = IsFlipped ? angle + droop * level : angle - 180f - droop * level;

            var middle = new Vector3(hand.x, settings.Hand.z, hand.y) + OnScreen(way * settings.ToolReach);
            // Away from the camera the tool is behind the body, else before it.
            Position = IsoView.PushBack(middle, way.y > AwayShare ? settings.ToolDepth : -settings.ToolDepth);

            // As far as the picture is long along its drooping axis; more of it is drop while it hangs.
            var hang = droop * (1f - level) * Mathf.Deg2Rad;
            var length = settings.LengthOf(toolId) / Mathf.Cos(droop * Mathf.Deg2Rad);
            var down = IsFlipped ? new Vector2(way.y, -way.x) : new Vector2(-way.y, way.x);
            Tip = middle + OnScreen(way * (length * Mathf.Cos(hang)) + down * (length * Mathf.Sin(hang)));
        }

        public Vector3 Position { get; }

        /// <summary>Degrees counter-clockwise on screen.</summary>
        public float Tilt { get; }

        public bool IsFlipped { get; }

        /// <summary>The muzzle.</summary>
        public Vector3 Tip { get; }

        private static Vector3 OnScreen(Vector2 offset)
        {
            return IsoView.Right * offset.x + IsoView.Up * offset.y;
        }
    }
}
