using System;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>How player bodies cut from sheets are placed, and how they hold a tool.</summary>
    [Serializable]
    public sealed class CharacterSettings
    {
        [Tooltip("Side length of a sheet cell, u on screen.")]
        [Min(0.1f)] public float CellSize = 1.9f;

        [Tooltip("Height in u over the feet of the middle of a cell.")]
        public float CellMiddle = 0.5f;

        [Header("Drifting")]
        [Tooltip("How far a body without speed floats up and down, u on screen.")]
        [Min(0f)] public float BobDistance = 0.08f;

        [Tooltip("Radians per second.")]
        public float BobRate = 2.094f;

        [Header("Held tool")]
        [Tooltip("The hand from the feet: to the right, forward, up. u.")]
        public Vector3 Hand = new Vector3(0.17f, 0.36f, 0.74f);

        [Tooltip("Middle of the tool in front of the hand, u on screen.")]
        public float ToolReach = 0.1f;

        [Tooltip("The pictures point down by this many degrees; a tool in use is held level.")]
        public float ToolDroop = 14f;

        [Tooltip("Time to lower the tool again after its last use, s.")]
        [Min(0.01f)] public float LowerSeconds = 0.25f;

        [Tooltip("Keeps the tool before or behind the body, u along the view.")]
        public float ToolDepth = 0.8f;

        [Tooltip("From the middle of the picture to its muzzle, u.")]
        public ToolLength[] Lengths =
        {
            new("TOL-601", 0.768f), new("TOL-602", 0.817f), new("TOL-603", 1.094f),
            new("TOL-604", 0.508f), new("TOL-605", 0.9f), new("TOL-606", 0.746f)
        };

        [Header("Ghosts")]
        [Min(0.01f)] public float GhostSeconds = 0.32f;
        [Range(0f, 1f)] public float GhostAlpha = 0.8f;

        [Tooltip("Share of the player's colour in a ghost.")]
        [Range(0f, 1f)] public float GhostColorShare = 0.55f;

        [Header("Behind furniture")]
        [Range(0f, 1f)] public float SeenThroughAlpha = 0.45f;

        [Tooltip("How far the faint picture is moved to the camera, u; more than anything on a stage is deep.")]
        public float SeenThroughNearer = 12f;

        public float LengthOf(string toolId)
        {
            foreach (var length in Lengths)
            {
                if (length.ToolId == toolId)
                {
                    return length.Length;
                }
            }
            return 0f;
        }

        [Serializable]
        public struct ToolLength
        {
            public string ToolId;
            public float Length;

            public ToolLength(string toolId, float length)
            {
                ToolId = toolId;
                Length = length;
            }
        }
    }
}
