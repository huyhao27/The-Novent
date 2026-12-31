using System;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// Asks the host to change the sender's active tool belt slot.
    /// Sent through IRequestChannel; the host identifies the sender from the connection.
    /// </summary>
    [Serializable]
    public struct SelectToolSlotRequest
    {
        public int SlotIndex;
    }
}
