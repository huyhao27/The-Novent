using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A player deliberately released cargo into the current scene.</summary>
    public readonly struct CargoDroppedEvent
    {
        public CargoDroppedEvent(Vector2 position)
        {
            Position = position;
        }

        public Vector2 Position { get; }
    }
}
