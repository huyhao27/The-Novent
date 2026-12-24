using System;
using UnityEngine;

namespace Novent.UI.Theme
{
    [Serializable]
    public struct SpriteEntry
    {
        [Tooltip("File name without the UI_ prefix, e.g. PanelMain or ButtonPrimary_Hover.")]
        public string Name;
        public Sprite Sprite;

        public SpriteEntry(string name, Sprite sprite)
        {
            Name = name;
            Sprite = sprite;
        }
    }
}
