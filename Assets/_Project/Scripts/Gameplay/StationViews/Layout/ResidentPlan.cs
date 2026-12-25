using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>A rescued person at their post, there once the milestone is reached.</summary>
    [Serializable]
    public sealed class ResidentPlan
    {
        [Tooltip("Visual catalog id, e.g. Ingrid.")]
        public string VisualId;

        public string MilestoneId;

        public string RoomId;

        [Tooltip("On the play plane, u.")]
        public Vector2 Position;

        [Tooltip("Name shown over the head.")]
        public string NameKey;

        [Tooltip("The pictures face screen right.")]
        public bool IsFacingLeft;

        public ResidentPlan()
        {
        }

        public ResidentPlan(string visualId, string milestoneId, string roomId, float x, float z, string nameKey, bool isFacingLeft)
        {
            VisualId = visualId;
            MilestoneId = milestoneId;
            RoomId = roomId;
            Position = new Vector2(x, z);
            NameKey = nameKey;
            IsFacingLeft = isFacingLeft;
        }
    }
}
