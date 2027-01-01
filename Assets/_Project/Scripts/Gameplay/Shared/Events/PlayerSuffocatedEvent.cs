using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    public readonly struct PlayerSuffocatedEvent
    {
        public PlayerSuffocatedEvent(PlayerId player)
        {
            Player = player;
        }

        public PlayerId Player { get; }
    }
}
