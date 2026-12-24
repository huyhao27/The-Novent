using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A player ran out of Oxy. Published on that player's machine.</summary>
    public readonly struct OxygenDepletedEvent
    {
        public OxygenDepletedEvent(PlayerId player)
        {
            Player = player;
        }

        public PlayerId Player { get; }
    }
}
