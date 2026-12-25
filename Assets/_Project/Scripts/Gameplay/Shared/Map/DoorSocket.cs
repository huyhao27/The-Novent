using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>The post beside a door that opens it when powered with the crew's key.</summary>
    public sealed class DoorSocket
    {
        public DoorSocket(string doorId, Vector2 position)
        {
            DoorId = doorId;
            Position = position;
        }

        public string DoorId { get; }

        public Vector2 Position { get; }

        /// <summary>Powered on this trip: the door is opening or open.</summary>
        public bool IsPowered { get; set; }
    }
}
