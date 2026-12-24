using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Keeps the camera on one spot: every dock must stay in view while the player runs around.</summary>
    public sealed class FixedTarget : ICameraTarget
    {
        public FixedTarget(Vector2 position)
        {
            Position = position;
        }

        public Vector2 Position { get; }

        public Vector2 LookAhead => Vector2.zero;
    }
}
