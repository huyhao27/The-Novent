using System;
using UnityEngine;

namespace Novent.UI.Theme
{
    [Serializable]
    public struct ColorEntry
    {
        public ColorRole Role;
        public Color Color;

        public ColorEntry(ColorRole role, Color color)
        {
            Role = role;
            Color = color;
        }
    }
}
