using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Expedition
{
    public readonly struct StationOxygenState
    {
        public StationOxygenState(PlayerId player, float amount, float capacity, bool isPumping)
        {
            Player = player;
            Amount = amount;
            Capacity = capacity;
            IsPumping = isPumping;
        }

        public PlayerId Player { get; }
        public float Amount { get; }
        public float Capacity { get; }
        public bool IsPumping { get; }
        public bool IsFull => Amount >= Capacity;
    }
}
