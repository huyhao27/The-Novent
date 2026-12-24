using System.IO;
using UnityEngine;

namespace Novent.Gameplay.Visuals.Art
{
    /// <summary>One picture of the art pack as the manifest describes it.</summary>
    public sealed class ArtRow
    {
        public ArtRow(string path, ArtKind kind, int width, int height)
        {
            Path = path;
            Kind = kind;
            Width = width;
            Height = height;
            Stem = System.IO.Path.GetFileNameWithoutExtension(path);
        }

        /// <summary>Path below the placeholder folder, e.g. Items/Icons/RES-101_HullShard_Icon.png.</summary>
        public string Path { get; }

        public string Stem { get; }

        public ArtKind Kind { get; }

        public int Width { get; }

        public int Height { get; }

        /// <summary>0 when the manifest leaves it blank.</summary>
        public float PixelsPerUnit { get; set; }

        public bool HasPivot { get; set; }

        public Vector2 Pivot { get; set; }

        public float WorldHeight { get; set; }

        /// <summary>Ground area in u; zero when unknown.</summary>
        public Vector2 Footprint { get; set; }

        public bool HasRoomPosition { get; set; }

        public Vector2 RoomPosition { get; set; }
    }
}
