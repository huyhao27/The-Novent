using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>A spot with no rules of its own: landmarks, area labels, pockets, sights, props. For views and the map screen.</summary>
    public sealed class MapMark
    {
        public MapMark(
            string id,
            string kind,
            Vector2 position,
            Vector2 size,
            float rotationDegrees,
            float height,
            string name = null,
            string note = null,
            float discoveryRadius = 0f,
            Vector2? pathStart = null,
            Vector2? pathEnd = null,
            IReadOnlyList<Vector2> pocketMouths = null)
        {
            Id = id;
            Kind = kind;
            Position = position;
            Size = size;
            RotationDegrees = rotationDegrees;
            Height = height;
            Name = name;
            Note = note;
            DiscoveryRadius = discoveryRadius;
            PathStart = pathStart ?? position;
            PathEnd = pathEnd ?? position;
            PocketMouths = pocketMouths;
        }

        public string Id { get; }

        public string Kind { get; }

        public Vector2 Position { get; }

        public Vector2 Size { get; }

        public float RotationDegrees { get; }

        public float Height { get; }

        /// <summary>Place name from the map content; null when it has none.</summary>
        public string Name { get; }

        /// <summary>One line about the place for the map screen; null when it has none.</summary>
        public string Note { get; }

        /// <summary>The map screen names the place once someone came this close, u; 0 = always known.</summary>
        public float DiscoveryRadius { get; }

        /// <summary>Points that uncover this pocket; null for other marks.</summary>
        public IReadOnlyList<Vector2> PocketMouths { get; }

        public Vector2 PathStart { get; }
        public Vector2 PathEnd { get; }
    }
}
