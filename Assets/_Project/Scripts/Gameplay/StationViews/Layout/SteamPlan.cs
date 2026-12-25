using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>A torn pipe that lets off steam while its space is broken.</summary>
    [Serializable]
    public sealed class SteamPlan
    {
        public string SpaceId;

        [Tooltip("On the play plane, u.")]
        public Vector2 Position;

        [Tooltip("Seconds of one puff.")]
        [Min(0.1f)] public float Seconds = 2f;

        public SteamPlan()
        {
        }

        public SteamPlan(string spaceId, float x, float z, float seconds)
        {
            SpaceId = spaceId;
            Position = new Vector2(x, z);
            Seconds = seconds;
        }
    }
}
