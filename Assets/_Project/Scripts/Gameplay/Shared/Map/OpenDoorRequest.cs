using System;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>Opens a door that has its condition met (key item, milestone, boss down).</summary>
    [Serializable]
    public struct OpenDoorRequest
    {
        public string DoorId;
    }
}
