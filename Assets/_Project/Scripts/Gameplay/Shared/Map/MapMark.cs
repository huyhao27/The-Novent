using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>A named spot with no rules of its own: landmarks, sights, props. For views and the map screen.</summary>
    public sealed class MapMark
    {
        public MapMark(string id, string kind, Vector2 position, Vector2 size, float rotationDegrees, float height)
        {
            Id = id;
            Kind = kind;
            Position = position;
            Size = size;
            RotationDegrees = rotationDegrees;
            Height = height;
        }

        public string Id { get; }

        public string Kind { get; }

        public Vector2 Position { get; }

        public Vector2 Size { get; }

        public float RotationDegrees { get; }

        public float Height { get; }
    }
}
