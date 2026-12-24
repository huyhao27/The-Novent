using System;

namespace Novent.Gameplay.Shared.Creatures
{
    /// <summary>A Stasis Gun hit.</summary>
    [Serializable]
    public struct StunCreatureRequest
    {
        public string CreatureId;
        public float Seconds;
    }
}
