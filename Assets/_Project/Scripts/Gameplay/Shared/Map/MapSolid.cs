using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>A solid the rules collide with: a circle or a rotated box on the play plane. Never moves.</summary>
    public sealed class MapSolid
    {
        private MapSolid(string id, string kind, Vector2 center, float height)
        {
            Id = id;
            Kind = kind;
            Center = center;
            Height = height;
            IsBlocking = true;
        }

        public string Id { get; }

        /// <summary>What it is (Wreck, Asteroid, Hull, CinderWall, CinderDoor…); picks its visual.</summary>
        public string Kind { get; }

        public Vector2 Center { get; }

        /// <summary>Visual height in u; 0 = invisible blocker.</summary>
        public float Height { get; }

        public bool IsCircle { get; private set; }

        public float Radius { get; private set; }

        /// <summary>Box width (x) and depth (y) before rotation.</summary>
        public Vector2 Size { get; private set; }

        /// <summary>Box rotation in the design data's direction: x' = x·cos − z·sin, z' = x·sin + z·cos.</summary>
        public float RotationDegrees { get; private set; }

        /// <summary>False for an open door.</summary>
        public bool IsBlocking { get; set; }

        /// <summary>How far a door has slid open, 0-1, for views. It stops blocking halfway.</summary>
        public float OpenShare { get; set; }

        public static MapSolid Circle(string id, string kind, Vector2 center, float radius, float height)
        {
            return new MapSolid(id, kind, center, height) { IsCircle = true, Radius = radius };
        }

        public static MapSolid Box(string id, string kind, Vector2 center, Vector2 size, float rotationDegrees, float height)
        {
            return new MapSolid(id, kind, center, height) { Size = size, RotationDegrees = rotationDegrees };
        }
    }
}
