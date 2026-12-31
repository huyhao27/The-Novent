using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The way home: a softly lit strip in front of the station with guide lamps on both sides.</summary>
    public sealed class CorridorView : TripView
    {
        private const float LightAlpha = 0.1f;
        // Lamps further from the player add nothing to the picture, u.
        private const float LampReach = 16f;
        // Lamps further apart than this are not joined by a cable.
        private const float CableReach = 7f;
        private const float LampRadius = 0.18f;

        private static readonly Color s_cable = new Color32(0x5B, 0x5E, 0x7C, 0xFF);
        private static readonly Color s_body = new Color32(0x14, 0x15, 0x31, 0xFF);
        private static readonly Color s_gold = new Color32(0xFF, 0xB4, 0x3C, 0xFF);

        private List<GuideLamp> _sites;
        private DoorNumbers _door;

        public CorridorView(TripViewKit kit)
            : base(kit)
        {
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

            for (var i = 0; i < _sites.Count; i++)
            {
                var lamp = _sites[i];
                Cable(i);
                Kit.UnderActors.AddGlow(lamp.Position.ToWorld(0.05f), LampRadius * 1.8f, s_body);
                if (BuoyLine.IsLit(lamp.Position.y, _door, frame.Time, Kit.Comfort.IsMotionReduced))
                {
                    Shine(lamp.Position, frame);
                }
            }
        }

        protected override void OnEnter()
        {
            // Only once: after a visit to another space the spawn is no longer at the airlock.
            if (_sites == null && Scene.ReturnArea is Rect corridor)
            {
                _door = DoorNumbers.Load(Kit.Game.Files);
                _sites = BuoyLine.Sites(corridor, _door);
            }
        }

        // Lamps out in space hang on a cable to the next one on their side.
        private void Cable(int index)
        {
            var lamp = _sites[index];
            for (var i = index - 1; i >= 0; i--)
            {
                var before = _sites[i];
                if (before.Position.x != lamp.Position.x)
                {
                    continue;
                }
                if (!before.IsInFloor && !lamp.IsInFloor && lamp.Position.y - before.Position.y < CableReach)
                {
                    Kit.UnderActors.AddGroundStrip(before.Position, lamp.Position, 0.09f, s_cable);
                }
                return;
            }
        }

        private void Shine(Vector2 place, in TripFrame frame)
        {
            Kit.Shapes.AddGlow(place.ToWorld(0.1f), LampRadius, s_gold);
            var soft = s_gold;
            soft.a = Kit.Settings.Ambient.GlowAlpha;
            Kit.Shapes.AddGlow(place.ToWorld(0.1f), 0.65f, soft);
            if (!Kit.Comfort.HasLights || (place - frame.Window.Focus).sqrMagnitude > LampReach * LampReach)
            {
                return;
            }

            var settings = Kit.Settings.Ambient;
            Kit.Lighting.AddLamp(new PointLight
            {
                Position = place, Height = settings.BuoyLightHeight, Radius = settings.BuoyLightRadius,
                Color = settings.BuoyLight, Strength = settings.BuoyLightStrength
            });
        }
    }
}
