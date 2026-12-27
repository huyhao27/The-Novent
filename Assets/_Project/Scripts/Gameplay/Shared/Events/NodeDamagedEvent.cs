using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A mining tool bit into a node once. Published on the miner's machine.</summary>
    public readonly struct NodeDamagedEvent
    {
        public NodeDamagedEvent(PlayerId player, string nodeId, string toolId)
        {
            Player = player;
            NodeId = nodeId;
            ToolId = toolId;
        }

        public PlayerId Player { get; }

        public string NodeId { get; }

        public string ToolId { get; }
    }
}
