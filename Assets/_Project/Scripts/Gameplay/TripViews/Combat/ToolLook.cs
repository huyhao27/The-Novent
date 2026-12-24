using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Colour and recoil of one tool.</summary>
    public readonly struct ToolLook
    {
        public ToolLook(Color color, float kick, float kickSeconds, float shakePixels, float shakeSeconds)
        {
            Color = color;
            Kick = kick;
            KickSeconds = kickSeconds;
            ShakePixels = shakePixels;
            ShakeSeconds = shakeSeconds;
        }

        public Color Color { get; }

        /// <summary>u the shot pushes back.</summary>
        public float Kick { get; }

        public float KickSeconds { get; }

        public float ShakePixels { get; }

        public float ShakeSeconds { get; }
    }
}
