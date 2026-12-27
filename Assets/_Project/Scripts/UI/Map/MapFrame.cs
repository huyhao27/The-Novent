using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>Which part of the map the window shows.</summary>
    public readonly struct MapFrame
    {
        public static readonly MapFrame Whole = new(1f, Vector2.zero);

        public MapFrame(float zoom, Vector2 offset)
        {
            Zoom = zoom;
            Offset = offset;
        }

        /// <summary>1 = the whole map fills the window.</summary>
        public float Zoom { get; }

        /// <summary>Where the middle of the map lies, pixels from the middle of the window.</summary>
        public Vector2 Offset { get; }

        public static MapFrame Lerp(MapFrame from, MapFrame to, float ratio)
        {
            return new MapFrame(Mathf.Lerp(from.Zoom, to.Zoom, ratio), Vector2.Lerp(from.Offset, to.Offset, ratio));
        }
    }
}
