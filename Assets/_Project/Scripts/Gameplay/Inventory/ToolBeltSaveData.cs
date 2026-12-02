using System;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Shared suit rack slot count saved with the world. Per-player tool choices reset to the
    /// configured starter tools when opening a world. Field names are the save format.
    /// </summary>
    [Serializable]
    public sealed class ToolBeltSaveData
    {
        public const string Key = "toolBelt";

        public int slotCount = ToolBeltService.DefaultSlotCount;
    }
}
