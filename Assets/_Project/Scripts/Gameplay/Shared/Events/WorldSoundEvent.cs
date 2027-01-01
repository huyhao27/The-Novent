using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A host-owned sound in the world. UI cues and player speech use separate local events.</summary>
    public readonly struct WorldSoundEvent
    {
        public WorldSoundEvent(string id, string place, Vector2 position, float volume = 1f, float pitch = 1f,
            float fadeSeconds = 0f, int variant = -1)
        {
            Id = id;
            Place = place;
            Position = position;
            Volume = volume;
            Pitch = pitch;
            FadeSeconds = fadeSeconds;
            Variant = variant;
        }

        public string Id { get; }
        public string Place { get; }
        public Vector2 Position { get; }
        public float Volume { get; }
        public float Pitch { get; }
        public float FadeSeconds { get; }
        public int Variant { get; }
    }
}
