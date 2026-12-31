using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Names and moving lines of attacks for the effect table.</summary>
    public static class AttackShapes
    {
        public const string Line = "Line";
        public const string Circle = "Circle";
        public const string Cone = "Cone";
        public const string ConeShort = "ConeShort";

        private const string DashType = "Dash";
        private const string ConeType = "Cone";
        private const float ShortReach = 3f;
        private const int ConePoints = 17;
        private const int CirclePoints = 41;
        private const int SweepPoints = 13;
        private const float ArrowBack = 0.4f;
        private const float ArrowSide = 0.4f;
        private const float SweepLength = 0.55f;
        private const float SweepReach = 0.88f;

        /// <summary>The Result of an attack: narrow ones are Line and ConeShort, wide ones Circle and Cone.</summary>
        public static string ResultOf(in AttackView attack)
        {
            return attack.Type switch
            {
                DashType or Line => Line,
                ConeType => attack.Radius > ShortReach ? Cone : ConeShort,
                _ => Circle
            };
        }

        public static float ReachOf(in AttackView attack)
        {
            return attack.Type is DashType or Line ? attack.Length : attack.Radius;
        }

        /// <summary>
        /// The line running through a warned area. A circle closes in on the body, a cone, a charge and a stab run
        /// out; it arrives when the attack does.
        /// </summary>
        /// <returns>How many points were written.</returns>
        public static int Warning(Vector2[] buffer, in AttackView attack, float bodyRadius)
        {
            var progress = Mathf.Clamp01(attack.Progress);
            switch (attack.Type)
            {
                case DashType:
                case Line:
                    var side = new Vector2(-attack.Direction.y, attack.Direction.x) * (attack.Width * ArrowSide);
                    var head = attack.Length * progress;
                    var back = attack.Origin + attack.Direction * Mathf.Max(0f, head - ArrowBack);
                    buffer[0] = back - side;
                    buffer[1] = attack.Origin + attack.Direction * head;
                    buffer[2] = back + side;
                    return 3;
                case ConeType:
                    return Arc(buffer, attack, attack.Radius * progress, -0.5f, 0.5f, ConePoints);
                default:
                    var radius = Mathf.Lerp(attack.Radius, bodyRadius, progress);
                    for (var i = 0; i < CirclePoints; i++)
                    {
                        var angle = i * Mathf.PI * 2f / (CirclePoints - 1);
                        buffer[i] = attack.Origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    }

                    return CirclePoints;
            }
        }

        /// <summary>The trail of an arm sweeping through a cone.</summary>
        /// <param name="progress">0–1 of the sweep.</param>
        public static int Sweep(Vector2[] buffer, in AttackView attack, float progress)
        {
            return Arc(buffer, attack, attack.Radius * SweepReach,
                Mathf.Max(0f, progress - SweepLength) - 0.5f, progress - 0.5f, SweepPoints);
        }

        // Shares of the cone's angle, -0.5 to 0.5.
        private static int Arc(Vector2[] buffer, in AttackView attack, float radius, float from, float to, int points)
        {
            var middle = Mathf.Atan2(attack.Direction.y, attack.Direction.x);
            for (var i = 0; i < points; i++)
            {
                var angle = middle + Mathf.Lerp(from, to, i / (points - 1f)) * attack.Angle * Mathf.Deg2Rad;
                buffer[i] = attack.Origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }

            return points;
        }
    }
}
