using System;
using TMPro;
using UnityEngine;

namespace Novent.UI.Theme
{
    [Serializable]
    public struct TextStyleEntry
    {
        public TextStyle Style;

        [Tooltip("Empty = the TextMeshPro default font.")]
        public TMP_FontAsset Font;

        [Tooltip("Pixels at the 1920x1080 reference size.")]
        public float Size;

        public TextStyleEntry(TextStyle style, float size)
        {
            Style = style;
            Font = null;
            Size = size;
        }
    }
}
