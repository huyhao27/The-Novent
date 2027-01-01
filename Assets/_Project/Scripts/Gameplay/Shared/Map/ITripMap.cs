using System.Collections.Generic;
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

        /// <summary>The map to read: Current, and between trips the belt the next trip will fly.</summary>
        MapScene Chart => Current;

        /// <summary>
        /// Below 1 while the rim current carries the local flyer: scale its own thrust (not a dash) by it.
        /// Valid after RimPush of the same step; 1 anywhere else.
        /// </summary>
        float RimInputFactor => 1f;

        /// <summary>Ids of the marks the crew knows today. Always the same set; screens may add to it.</summary>
        ISet<string> Seen { get; }

        bool TryGetScene(string sceneId, out MapScene scene);

        bool TryFindNode(string nodeId, out MapNode node);

        /// <summary>Reason shown when a portal cannot be used now.</summary>
        Verdict CheckPortal(string portalId);

        /// <summary>
        /// Extra velocity (u/s) of the open rim's current on the local flyer. It ramps up past the shore, carries the
        /// flyer back to where they left and fades out inside, so it remembers earlier calls: call it exactly once per
        /// simulation step, with the position before moving, and only for the local flyer. Zero inside the map.
        /// Teleports and scene changes need nothing: a jump larger than a step's flight resets it.
        /// </summary>
        Vector2 RimPush(Vector2 position);
    }
}
