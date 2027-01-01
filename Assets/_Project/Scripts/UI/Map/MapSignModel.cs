using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>One mark to draw on the map.</summary>
    public struct MapSignModel
    {
        public MapSign Sign;
        public Vector2 Position;

        /// <summary>Theme sprite; null = only a name.</summary>
        public string Sprite;
        public string Name;
        public string Note;

        /// <summary>The note shows only while the mark is the chosen one.</summary>
        public bool IsNoteForChosen;
    }
}
