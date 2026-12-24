using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>A one-use Oxy refill.</summary>
    public sealed class OxygenCachePoint
    {
        public OxygenCachePoint(string id, Vector2 position, float amount, float holdSeconds)
        {
            Id = id;
            Position = position;
            Amount = amount;
            HoldSeconds = holdSeconds;
        }

        public string Id { get; }

        public Vector2 Position { get; }

        public float Amount { get; }

        public float HoldSeconds { get; }

        public bool IsUsed { get; set; }
    }
}
