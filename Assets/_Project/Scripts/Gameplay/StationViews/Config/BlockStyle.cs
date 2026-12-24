using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>How the gray-box block of one kind looks.</summary>
    [Serializable]
    public sealed class BlockStyle
    {
        public string Kind;

        public Color32 Color = new(255, 255, 255, 255);

        [Tooltip("Visual catalog id whose textures the block borrows; empty = plain colour. A catalog row for the kind itself wins.")]
        public string ArtId;

        public BlockStyle()
        {
        }

        public BlockStyle(string kind, byte r, byte g, byte b, string artId = null)
        {
            Kind = kind;
            Color = new Color32(r, g, b, 255);
            ArtId = artId;
        }
    }
}
