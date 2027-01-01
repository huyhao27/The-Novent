using UnityEngine;

namespace Novent.Gameplay.Shared.Creatures
{
    /// <summary>Shape and progress of an attack, so views can draw the warning.</summary>
    public readonly struct AttackView
    {
        public AttackView(string type, Vector2 origin, Vector2 direction, float length, float width, float radius, float angle, float progress, bool isActive, string id = null, float elapsed = 0f, float duration = 0f)
        {
            Type = type;
            Origin = origin;
            Direction = direction;
            Length = length;
            Width = width;
            Radius = radius;
            Angle = angle;
            Progress = progress;
            IsActive = isActive;
            Id = id;
            Elapsed = elapsed;
            Duration = duration;
        }

        /// <summary>Dash, Line, Area or Cone.</summary>
        public string Type { get; }

        public Vector2 Origin { get; }

        public Vector2 Direction { get; }

        public float Length { get; }

        public float Width { get; }

        public float Radius { get; }

        public float Angle { get; }

        /// <summary>0–1 of the current part (warning or active).</summary>
        public float Progress { get; }

        /// <summary>The pattern running, so a picture can tell two attacks of one shape apart.</summary>
        public string Id { get; }

        /// <summary>Seconds into the current part and its length.</summary>
        public float Elapsed { get; }

        public float Duration { get; }

        /// <summary>False = warning, true = hurts now.</summary>
        public bool IsActive { get; }
    }
}
