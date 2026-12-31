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

        [Tooltip("Where the way from the hub to the spot crosses the wall of the room, on the play plane, u. "
            + "The roof opens and the name shows by the distance to it.")]
        public Vector2 Door;

        public RoomSpotPlan()
        {
        }

        public RoomSpotPlan(string roomId, float x, float z, float doorX, float doorZ)
        {
            RoomId = roomId;
            Position = new Vector2(x, z);
            Door = new Vector2(doorX, doorZ);
        }
    }
}
