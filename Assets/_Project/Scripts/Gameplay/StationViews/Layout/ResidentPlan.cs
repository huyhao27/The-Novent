using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// A rescued person. From the milestone on they sit by the cryo pods; once the room of their work is
    /// repaired they stand there.
    /// </summary>
    [Serializable]
    public sealed class ResidentPlan
    {
        [Tooltip("Speaker id of Dialogue.csv, e.g. ingrid.")]
        public string Id;

        [Tooltip("Picture sheet in the visual catalog.")]
        public string SheetId;

        public string MilestoneId;

        [Tooltip("Where they work.")]
        public string RoomId;

        [Tooltip("At work, on the play plane, u.")]
        public Vector2 Post;

        [Tooltip("Until the room is repaired: beside the cryo pods, u.")]
        public Vector2 Bunk;

        [Tooltip("Name shown over the head.")]
        public string NameKey;

        [Tooltip("The pictures face screen left; at work this person looks the other way.")]
        public bool IsPostFlipped;

        public ResidentPlan()
        {
        }

        public ResidentPlan(string id, string sheetId, string milestoneId, string roomId, Vector2 post, Vector2 bunk, string nameKey,
            bool isPostFlipped)
        {
            Id = id;
            SheetId = sheetId;
            MilestoneId = milestoneId;
            RoomId = roomId;
            Post = post;
            Bunk = bunk;
            NameKey = nameKey;
            IsPostFlipped = isPostFlipped;
        }
    }
}
