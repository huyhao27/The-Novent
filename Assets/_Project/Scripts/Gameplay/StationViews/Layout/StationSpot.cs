using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>An E spot in plane coordinates.</summary>
    public readonly struct StationSpot
    {
        public StationSpot(string roomId, Vector2 position, Vector2 door)
        {
            RoomId = roomId;
            Position = position;
            Door = door;
        }

        public string RoomId { get; }

        public Vector2 Position { get; }

        /// <summary>Where one walks through the wall of the room.</summary>
        public Vector2 Door { get; }
    }
}
