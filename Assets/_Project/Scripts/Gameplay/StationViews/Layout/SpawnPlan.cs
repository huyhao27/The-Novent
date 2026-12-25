using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Where the walker starts, on the play plane.</summary>
    [Serializable]
    public sealed class SpawnPlan
    {
        public StationSpawn Spawn;

        public Vector2 Position;

        public Vector2 Facing;

        public SpawnPlan()
        {
        }

        public SpawnPlan(StationSpawn spawn, float x, float z, float facingX, float facingZ)
        {
            Spawn = spawn;
            Position = new Vector2(x, z);
            Facing = new Vector2(facingX, facingZ);
        }
    }
}
