using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The local player tried to dash with too little oxygen.</summary>
    public readonly struct PlayerDashDeniedEvent
    {
        public PlayerDashDeniedEvent(PlayerId player)
        {
            Player = player;
        }

        public PlayerId Player { get; }
    }
}
