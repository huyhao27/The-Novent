using System;

namespace Novent.Gameplay.Shared.Creatures
{
    /// <summary>The sender's Tether caught or let go of a creature; a held one struggles instead of thinking.</summary>
    [Serializable]
    public struct HoldCreatureRequest
    {
        public string CreatureId;
        public bool IsHeld;
    }
}
