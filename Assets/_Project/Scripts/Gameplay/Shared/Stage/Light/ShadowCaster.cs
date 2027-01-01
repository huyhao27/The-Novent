using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Something standing on the floor that keeps the light off it.</summary>
    public struct ShadowCaster
    {
        /// <summary>Corners of its foot in order; null = round, see Radius.</summary>
        public Vector2[] Foot;

        public Vector2 Position;
        public float Radius;
        public float Height;

        /// <summary>People always throw a shadow one can find them by.</summary>
        public bool IsPerson;

        public object SilhouetteKey;

        public static ShadowCaster Round(Vector2 position, float radius, float height)
        {
            return new ShadowCaster { Position = position, Radius = radius, Height = height };
        }

        public static ShadowCaster Person(Vector2 position)
        {
            return new ShadowCaster { Position = position, Radius = 0.2f, Height = 1f, IsPerson = true };
        }

        public static ShadowCaster Standing(Vector2[] foot, float height)
        {
            var middle = Vector2.zero;
            foreach (var corner in foot)
            {
                middle += corner / foot.Length;
            }

            return new ShadowCaster { Foot = foot, Position = middle, Height = height };
        }
    }
}
