using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// How bright every spot of the picture is: base light, rooms, then lamps, each with a pool on the floor
    /// and a halo around the bulb. 1 = as painted.
    /// </summary>
    public sealed class LightMap
    {
        private const float HaloRadius = 0.55f;
        private const float HaloStrength = 0.7f;

        private readonly LightSettings _settings;

        public LightMap(LightSettings settings)
        {
            _settings = settings;
        }

        /// <summary>Light outside every room.</summary>
        public Color Base { get; set; } = Color.white;

        public List<LitRoom> Rooms { get; } = new();

        public List<PointLight> Lights { get; } = new();

        /// <summary>A colour at a brightness, its strongest channel being that bright.</summary>
        public static Color Tone(Color color, float brightness)
        {
            var strongest = Mathf.Max(color.maxColorComponent, 0.001f);
            return new Color(color.r * brightness / strongest, color.g * brightness / strongest, color.b * brightness / strongest, 1f);
        }

        /// <param name="plane">The floor point shown at the spot.</param>
        public Color At(Vector2 plane)
        {
            var light = Base;
            for (var i = 0; i < Rooms.Count; i++)
            {
                var room = Rooms[i];
                if (IsInside(room.Floor, plane))
                {
                    light = Color.LerpUnclamped(light, room.Ambient * CornerAt(room, plane), room.Weight);
                }
            }

            for (var i = 0; i < Lights.Count; i++)
            {
                var lamp = Lights[i];
                if (lamp.Room is Rect room && !IsInside(room, plane))
                {
                    continue;
                }

                var offset = plane - lamp.Position;
                var share = Falloff(offset.magnitude / lamp.Radius)
                    + HaloStrength * Falloff(IsoView.ToScreen(offset, -lamp.Height).magnitude / (lamp.Radius * HaloRadius));
                light += lamp.Color * (lamp.Strength * share);
            }

            return Soften(light);
        }

        // Overlapping lamps close in on the strongest gain without a flat patch, and keep their colour.
        private Color Soften(Color light)
        {
            var strongest = light.maxColorComponent;
            if (strongest <= 1f)
            {
                return light;
            }

            var room = _settings.MaxGain - 1f;
            var scale = (1f + room * (1f - Mathf.Exp((1f - strongest) / room))) / strongest;
            return new Color(light.r * scale, light.g * scale, light.b * scale, 1f);
        }

        private static float Falloff(float share)
        {
            if (share >= 1f)
            {
                return 0f;
            }

            var left = 1f - share * share;
            return left * left;
        }

        // A spot belongs to a room when it shows its floor or one of its walls.
        private bool IsInside(Rect room, Vector2 plane)
        {
            return room.Contains(plane) || room.Contains(IsoView.UnderHeight(plane, _settings.WallHeight / 2f)) ||
                room.Contains(IsoView.UnderHeight(plane, _settings.WallHeight));
        }

        private float CornerAt(in LitRoom room, Vector2 plane)
        {
            if (!room.Floor.Contains(plane))
            {
                return 1f;
            }

            var toWall = Mathf.Min(
                Mathf.Min(plane.x - room.Floor.xMin, room.Floor.xMax - plane.x),
                Mathf.Min(plane.y - room.Floor.yMin, room.Floor.yMax - plane.y));
            var layers = _settings.CornerLayers * Mathf.Clamp01(1f - toWall / _settings.CornerWidth);
            return Mathf.Pow(1f - room.CornerDark, layers);
        }
    }
}
