using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>The point on a room's furniture where E works, on the play plane.</summary>
    [Serializable]
    public sealed class RoomSpotPlan
    {
        public string RoomId;

        public Vector2 Position;

        public RoomSpotPlan()
        {
        }

        public RoomSpotPlan(string roomId, float x, float z)
        {
            RoomId = roomId;
            Position = new Vector2(x, z);
        }
    }
}
