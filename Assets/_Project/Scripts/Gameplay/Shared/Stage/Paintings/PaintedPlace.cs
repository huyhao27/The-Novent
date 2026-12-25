using System;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>The layered painting of one place. Built from its paintings.json by Novent/Art/Rebuild Painted Places.</summary>
    public sealed class PaintedPlace : ScriptableObject
    {
        [Tooltip("Referenced here so that builds contain it.")]
        public Shader Shader;

        [Tooltip("Layers of other depths are in place when the camera looks here.")]
        public Vector2 Center;

        [Tooltip("The part of the map it belongs to; empty = shown everywhere.")]
        public PaintedOutline[] Outlines = Array.Empty<PaintedOutline>();

        [Tooltip("Ids of map things that are part of the painting.")]
        public string[] Replaces = Array.Empty<string>();

        public PaintedPiece[] Pieces = Array.Empty<PaintedPiece>();
    }
}
