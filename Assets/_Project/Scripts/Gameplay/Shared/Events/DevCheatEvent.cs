using Novent.Core.Session;
using Novent.Gameplay.Shared.DevTools;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// The host accepted a cheat that another module owns (items, Tally, teleport, Oxy). That module
    /// applies it as if the player had earned it. Published on the host, dev builds only.
    /// </summary>
    public readonly struct DevCheatEvent
    {
        public DevCheatEvent(PlayerId player, DevCheatRequest request)
        {
            Player = player;
            Request = request;
        }

        public PlayerId Player { get; }

        public DevCheatRequest Request { get; }
    }
}
