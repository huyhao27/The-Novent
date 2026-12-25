using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The way home: a softly lit strip in front of the station with pulsing buoys on both sides.</summary>
    public sealed class CorridorView : TripView
    {
        private const float LightAlpha = 0.1f;
        // Lamps further from the player add nothing to the picture, u.
        private const float LampReach = 16f;

        private readonly MarkerSet _buoys;
        private readonly LightFlickerDef _pulse;
        private List<Vector2> _sites;

        public CorridorView(TripViewKit kit)
            : base(kit)
        {
            _buoys = new MarkerSet(kit);
            _pulse = FindPulse(kit);
        }

        public override void Refresh(in TripFrame frame)
        {
            if (!(Scene.ReturnArea is Rect corridor))
            {
                return;
            }
            var light = Kit.Settings.Colors.Corridor;
            light.a = LightAlpha;
            var edge = new Color(light.r, light.g, light.b, 0f);
            var half = new Rect(corridor.min, new Vector2(corridor.width / 2f, corridor.height));
            Kit.Shapes.AddGroundGradient(half, edge, light);
            half.x = corridor.center.x;
            Kit.Shapes.AddGroundGradient(half, light, edge);

            _buoys.Resize(_sites.Count);
            for (var i = 0; i < _sites.Count; i++)
            {
                var pose = Kit.Floats.Pose(FloatIds.Buoy, VisualIds.CorridorBuoy, _sites[i], frame.Time);
                var marker = Marker.Of(VisualIds.CorridorBuoy, VisualStates.Default, _sites[i]);
                marker.Height = pose.Height;
                marker.Tilt = pose.Tilt;
                _buoys.Draw(i, marker, frame.Window);
                Shine(i, _sites[i], frame);
            }
        }

        protected override void OnEnter()
        {
            // Only once: after a visit to another space the spawn is no longer at the airlock.
            if (_sites == null && Scene.ReturnArea is Rect corridor)
            {
                _sites = BuoyLine.Sites(corridor, Scene.Spawn, Kit.Settings.Motion);
            }
        }

        protected override void OnLeave()
        {
            _buoys.Clear();
        }

        private static LightFlickerDef FindPulse(TripViewKit kit)
        {
            foreach (var row in kit.Game.Content.Rows("LightFlicker"))
            {
                var flicker = new LightFlickerDef(row);
                if (flicker.Kind == LightFlickerKind.Pulse)
                {
                    return flicker;
                }
            }

            return LightFlickerDef.Steady;
        }

        private void Shine(int index, Vector2 place, in TripFrame frame)
        {
            if (!Kit.Comfort.HasLights || (place - frame.Window.Focus).sqrMagnitude > LampReach * LampReach)
            {
                return;
            }

            var settings = Kit.Settings.Ambient;
            var level = Kit.Comfort.IsFlickerReduced
                ? 1f
                : Mathf.Lerp(settings.BuoyLowest, 1f, FlickerMath.Level(_pulse, index, false, frame.Time, out _));
            Kit.Lighting.AddLamp(new PointLight
            {
                Position = place, Height = settings.BuoyLightHeight, Radius = settings.BuoyLightRadius,
                Color = settings.BuoyLight, Strength = settings.BuoyLightStrength * level
            });
            var glow = settings.BuoyGlow;
            glow.a = settings.GlowAlpha * level;
            Kit.Shapes.AddGlow(place.ToWorld(settings.BuoyGlowHeight), settings.BuoyGlowRadius, glow);
        }
    }
}
