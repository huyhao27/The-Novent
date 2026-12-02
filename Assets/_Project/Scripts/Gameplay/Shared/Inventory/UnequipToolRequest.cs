using System;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// Asks the host to unequip a tool from a slot on the sender's tool belt.
    /// Sent through IRequestChannel; the host identifies the sender from the connection.
    /// </summary>
    [Serializable]
    public struct UnequipToolRequest
    {
        public int SlotIndex;
    }
}
