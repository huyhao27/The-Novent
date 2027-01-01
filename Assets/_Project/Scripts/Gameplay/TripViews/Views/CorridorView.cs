using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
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

        private static readonly Color s_cable = new Color32(0x5B, 0x5E, 0x7C, 0xFF);
        private static readonly Color s_shadow = new Color32(0x12, 0x10, 0x28, 0x73);
        private static readonly Color s_gold = new Color32(0xFF, 0xB4, 0x3C, 0xFF);

        private const float PixelsPerUnit = 216f;

        // Size of each lamp picture and how far its point lies above the bottom, px.
        private static readonly Vector3 s_floorLamp = new(205f, 155f, 77.5f);
        private static readonly Vector3 s_clampLamp = new(134f, 122f, 58.9f);

        private readonly List<FlatPicture> _pictures = new();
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
                var isLit = BuoyLine.IsLit(lamp.Position.y, _door, frame.Time, Kit.Comfort.IsMotionReduced);
                if (i < _pictures.Count)
                {
                    Show(_pictures[i], lamp, isLit);
                }
                if (lamp.IsInFloor)
                {
                    // Contact shadow of a sunk lamp.
                    Kit.UnderActors.AddSoftEllipse(lamp.Position.ToWorld(0.03f), new Vector2(0.42f, 0.3f), 0f, s_shadow);
                }
                if (isLit)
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
                var place = Kit.Paintings.Load(PaintedIds.Mooring);
                for (var i = 0; place != null && i < _sites.Count; i++)
                {
                    _pictures.Add(new FlatPicture("Guide Lamp", Kit.Root, place.Shader, false, DrawOrder.Actors - 1));
                }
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

        protected override void OnLeave()
        {
            foreach (var picture in _pictures)
            {
                picture.Hide();
            }
        }

        public override void Dispose()
        {
            foreach (var picture in _pictures)
            {
                picture.Dispose();
            }
            _pictures.Clear();
        }

        private void Show(FlatPicture picture, GuideLamp lamp, bool isLit)
        {
            var id = (lamp.IsInFloor ? "GUIDE_FloorLamp_" : "GUIDE_ClampLamp_") + (isLit ? "On" : "Off");
            var cut = lamp.IsInFloor ? s_floorLamp : s_clampLamp;
            picture.Show(Kit.Game.Catalog.TryGet(id, VisualStates.Default, out var entry) ? entry.Sprite : null, lamp.Position,
                FlatPicture.Around(cut.x / 2f, cut.y - cut.z, cut.x, cut.y, PixelsPerUnit));
        }

        private void Shine(Vector2 place, in TripFrame frame)
        {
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
