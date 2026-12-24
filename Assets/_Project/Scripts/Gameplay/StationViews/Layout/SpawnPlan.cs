using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Where the walker starts, in a room's own coordinates.</summary>
    [Serializable]
    public sealed class SpawnPlan
    {
        public StationSpawn Spawn;

        public string RoomId;

        public Vector2 Position;

        public Vector2 Facing;

        public SpawnPlan()
        {
        }

        public SpawnPlan(StationSpawn spawn, string roomId, float x, float z, float facingX, float facingZ)
        {
            Spawn = spawn;
            RoomId = roomId;
            Position = new Vector2(x, z);
            Facing = new Vector2(facingX, facingZ);
        }
    }
}
