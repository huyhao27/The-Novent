using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>What happens when a solid stands between the camera and the player.</summary>
    [Serializable]
    public sealed class CoverSettings
    {
        [Tooltip("Half width and half height of the see-through hole, u on screen.")]
        public Vector2 Hole = new Vector2(2.5f, 1.75f);
        [Min(0.01f)] public float SoftEdge = 0.5f;
        [Tooltip("Share of the solid that stays in the middle of the hole.")]
        [Range(0f, 1f)] public float Keep = 0.25f;
        [Min(0.01f)] public float OpenSeconds = 0.15f;
        [Min(0.01f)] public float CloseSeconds = 0.25f;
        [Tooltip("Lower solids never count as hiding someone, u.")]
        public float MinHeight = 0.5f;
        [Tooltip("The player counts as hidden when any of these heights is, u.")]
        public float[] Probes = { 0.1f, 0.5f, 1f };
        public float BodyHeight = 1f;

        [Tooltip("Dash and gap of the outline round a hidden player, u.")]
        public Vector2 OutlineDash = new Vector2(0.093f, 0.065f);
        public float OutlineWidth = 0.028f;
        public float OutlineInkWidth = 0.056f;
    }
}
