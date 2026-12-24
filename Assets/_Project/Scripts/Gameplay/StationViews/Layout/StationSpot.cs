using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>An E spot in plane coordinates.</summary>
    public readonly struct StationSpot
    {
        public StationSpot(string roomId, Vector2 position, Vector2 sparkPosition)
        {
            RoomId = roomId;
            Position = position;
            SparkPosition = sparkPosition;
        }

        public string RoomId { get; }

        public Vector2 Position { get; }

        public Vector2 SparkPosition { get; }
    }
}
