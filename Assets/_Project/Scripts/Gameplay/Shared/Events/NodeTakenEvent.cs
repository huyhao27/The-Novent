using Novent.Core.Session;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A node was emptied by a player. Its loot goes to that player's Cargo. Published on every machine.</summary>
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
