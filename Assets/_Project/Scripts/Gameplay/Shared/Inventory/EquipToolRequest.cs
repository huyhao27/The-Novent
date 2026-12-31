using System;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// Asks the host to equip a tool into a slot on the sender's tool belt.
    /// Sent through IRequestChannel; the host identifies the sender from the connection.
    /// </summary>
    [Serializable]
    public struct EquipToolRequest
    {
        public int SlotIndex;
        public string ToolId;
    }
}
