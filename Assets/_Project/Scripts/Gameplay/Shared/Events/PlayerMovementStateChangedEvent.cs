using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// Published on the machine simulating a player's flight when its movement state changes
    /// (not every frame). Local only: other machines learn it from synced state once the netcode lands.
    /// </summary>
    public readonly struct PlayerMovementStateChangedEvent
    {
        public PlayerMovementStateChangedEvent(PlayerId player, PlayerMovementState previous, PlayerMovementState current)
        {
            Player = player;
            Previous = previous;
            Current = current;
        }

        public PlayerId Player { get; }
        public PlayerMovementState Previous { get; }
        public PlayerMovementState Current { get; }
    }
}
