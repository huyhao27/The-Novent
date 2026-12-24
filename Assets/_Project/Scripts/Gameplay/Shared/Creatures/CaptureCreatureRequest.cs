using System;

namespace Novent.Gameplay.Shared.Creatures
{
    /// <summary>The sender finished capturing a creature. The host checks it is still there and removes it.</summary>
    [Serializable]
    public struct CaptureCreatureRequest
    {
        public string CreatureId;
    }
}
