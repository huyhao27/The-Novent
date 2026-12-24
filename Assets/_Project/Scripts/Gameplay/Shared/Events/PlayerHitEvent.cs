using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A hit landed on a flyer. Published on that player's machine.</summary>
    public readonly struct PlayerHitEvent
    {
        public PlayerHitEvent(PlayerId player, FlyerHit hit)
        {
            Player = player;
            Hit = hit;
        }

        public PlayerId Player { get; }

        public FlyerHit Hit { get; }
    }
}
