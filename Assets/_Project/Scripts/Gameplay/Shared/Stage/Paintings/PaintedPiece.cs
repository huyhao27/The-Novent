using System;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>One picture of a painted place, as the builder wrote it.</summary>
    [Serializable]
    public sealed class PaintedPiece
    {
        [Tooltip("Shared by a lamp and the piece it hangs on, see PaintedLamps.")]
        public string Key;

        public Texture2D Texture;
        public PaintedLayer Layer;

        [Tooltip("Top left corner on screen, u from the spot of the world origin: right, up.")]
        public Vector2 Corner;

        [Tooltip("u on screen.")]
        public Vector2 Size;

        [Tooltip("Corners of the foot on the ground, for standing pieces.")]
        public Vector2[] Foot;

        public float Height;

        [Tooltip("Walls throw no shadow: the lamps hang inside.")]
        public bool IsWall;

        public PaintedShow Show;
        public string SharedWith;

        [Tooltip("Shown only while this door is closed.")]
        public string DoorId;

        [Tooltip("Pieces of one item move together.")]
        public int Item;

        [Tooltip("This is picture Frame of FrameCount, changing over FrameSeconds.")]
        public int Frame;

        public int FrameCount;
        public float FrameSeconds;

        [Tooltip("Goes dark once in this many seconds; 0 = steady.")]
        public float BlinkSeconds;

        [Tooltip("A broken monitor: its picture tears before it goes dark.")]
        public bool IsTornScreen;

        public bool IsMoving => FrameCount > 1 || BlinkSeconds > 0f;

        /// <summary>Middle on screen, u from the spot of the world origin.</summary>
        public Vector2 Middle => Corner + new Vector2(Size.x, -Size.y) / 2f;
    }
}
