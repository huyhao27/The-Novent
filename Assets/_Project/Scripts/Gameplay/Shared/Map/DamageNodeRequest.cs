using System;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>A mining tool hit a node. The host breaks it at 0 durability and publishes NodeTakenEvent.</summary>
    [Serializable]
    public struct DamageNodeRequest
    {
        public string NodeId;
        public float Amount;
    }
}
