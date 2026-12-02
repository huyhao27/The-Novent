using System;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// Asks the host to move an item stack between the sender's bag and the shared station storage.
    /// Sent through IRequestChannel; the host identifies the sender from the connection.
    /// </summary>
    [Serializable]
    public struct TransferItemRequest
    {
        public TransferDirection Direction;
        public string ItemId;
        public int Amount;
    }
}
