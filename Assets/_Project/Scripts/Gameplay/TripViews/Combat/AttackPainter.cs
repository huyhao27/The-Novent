using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The orange outline of an attack: exactly the area that hurts, never filled.</summary>
    public sealed class AttackPainter
    {
        private const string Dash = "Dash";
        private const string Line = "Line";
        private const string Cone = "Cone";

        private readonly Vector2[] _outline = new Vector2[OutlineMath.MaxPoints];
        private readonly TripViewKit _kit;

        public AttackPainter(TripViewKit kit)
        {
            _kit = kit;
        }

        public void Draw(AttackView attack, float time)
        {
            var settings = _kit.Settings.Combat;
            var color = _kit.Settings.Colors.Danger;
            color.a = attack.IsActive ? 1f : AlphaOf(attack.Progress, _kit.Comfort.IsFlickerReduced ? 0f : time, settings);
            var width = attack.IsActive ? settings.ActiveWidth : settings.WarningWidth;
            _kit.Shapes.AddOutline(_outline, Trace(attack), true, width, color);
        }

        /// <summary>Steady first, blinking when the hit is about to come.</summary>
        public static float AlphaOf(float progress, float time, CombatViewSettings settings)
        {
            var isBlinking = progress >= 1f - settings.BlinkShare;
            return isBlinking && Mathf.FloorToInt(time * settings.BlinkRate) % 2 == 0 ? 1f : settings.WarningAlpha;
        }

        private int Trace(AttackView attack)
        {
            return attack.Type switch
            {
                Dash or Line => OutlineMath.Strip(_outline, attack.Origin, attack.Origin + attack.Direction * attack.Length, attack.Width),
                Cone => OutlineMath.Cone(_outline, attack.Origin, attack.Direction, attack.Radius, attack.Angle),
                _ => OutlineMath.Circle(_outline, attack.Origin, attack.Radius)
            };
        }
    }
}
