using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>
    /// The current trip's map. Same seed, same map on every machine. Nodes, caches, doors and beacons
    /// change through requests handled on the host.
    /// </summary>
    public interface ITripMap
    {
        /// <summary>Null between trips.</summary>
        MapScene Current { get; }

        bool TryGetScene(string sceneId, out MapScene scene);

        bool TryFindNode(string nodeId, out MapNode node);

        /// <summary>Reason shown when a portal cannot be used now.</summary>
        Verdict CheckPortal(string portalId);

        /// <summary>Extra velocity the open rim pushes a body back with; zero inside the map.</summary>
        Vector2 RimPush(Vector2 position);
    }
}
