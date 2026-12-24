using Novent.Core.Session;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// A node was emptied by a player. A Loose item goes into that player's Cargo, what does not fit drops;
    /// a broken Node or an opened Container drops its loot for anyone. Published on every machine.
    /// </summary>
    public readonly struct NodeTakenEvent
    {
        public NodeTakenEvent(PlayerId player, MapNode node)
        {
            Player = player;
            Node = node;
        }

        public PlayerId Player { get; }

        public MapNode Node { get; }
    }
}
