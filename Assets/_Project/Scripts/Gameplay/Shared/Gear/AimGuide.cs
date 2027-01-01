using UnityEngine;

namespace Novent.Gameplay.Shared.Gear
{
    /// <summary>Local weapon preview. Length is in u along Direction; only a hit or far target has a marker.</summary>
    public readonly struct AimGuide
    {
        public AimGuide(AimGuideKind kind, Vector2 origin, Vector2 direction, float length, bool isStick,
            Vector2 target = default, float radius = 0f)
        {
            Kind = kind;
            Origin = origin;
            Direction = direction;
            Length = length;
            IsStick = isStick;
            Target = target;
            Radius = radius;
        }

        public AimGuideKind Kind { get; }
        public Vector2 Origin { get; }
        public Vector2 Direction { get; }
        public float Length { get; }
        public bool IsStick { get; }
        public Vector2 Target { get; }
        public float Radius { get; }
    }
}
