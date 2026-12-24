using System;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>Gray-box colour of one solid kind without textures.</summary>
    [Serializable]
    public struct KindColor
    {
        public string Kind;
        public Color32 Color;

        public KindColor(string kind, byte r, byte g, byte b)
        {
            Kind = kind;
            Color = new Color32(r, g, b, 255);
        }
    }
}
