using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The host accepted a return by recall beacon.</summary>
    public readonly struct RecallCompletedEvent
    {
        public RecallCompletedEvent(Vector2 position)
        {
            Position = position;
        }

        public Vector2 Position { get; }
    }
}
