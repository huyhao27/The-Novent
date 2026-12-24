using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>The point on a room's furniture where E works, in the room's own coordinates.</summary>
    [Serializable]
    public sealed class RoomSpotPlan
    {
        public string RoomId;

        public Vector2 Position;

        [Tooltip("Where sparks jump while the room is broken.")]
        public Vector2 SparkPosition;

        public RoomSpotPlan()
        {
        }

        public RoomSpotPlan(string roomId, float x, float z, float sparkX = 0f, float sparkZ = 0f)
        {
            RoomId = roomId;
            Position = new Vector2(x, z);
            SparkPosition = new Vector2(sparkX, sparkZ);
        }
    }
}
