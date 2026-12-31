using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// How bright every spot of the picture is: base light, rooms, then lamps, each with a pool on the floor
    /// and a halo around the bulb. 1 = as painted.
    /// </summary>
    public sealed class LightMap
    {
        private const float HaloRadius = 0.55f;
        private const float HaloStrength = 0.7f;
        private const float HangingHaloRadius = 0.8f;
        // The part of a lamp above full strength: its pool, its spot round the bulb and how much of it counts.
        private const float BurnRadius = 0.75f;
        private const float CoreRadius = 0.4f;
        private const float BurnShare = 0.5f;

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

            var burn = Color.clear;
            for (var i = 0; i < Lights.Count; i++)
            {
                var lamp = Lights[i];
                var offset = plane - lamp.Position;
                var onFloor = lamp.IsHanging ? 2f : offset.sqrMagnitude / (lamp.Radius * lamp.Radius);
                var haloRadius = lamp.Radius * (lamp.IsHanging ? HangingHaloRadius : HaloRadius);
                var onBulb = lamp.IsFloorOnly ? 2f : IsoView.ToScreen(offset, -lamp.Height).sqrMagnitude / (haloRadius * haloRadius);

                // Most lamps are too far away; asking for the room last saves the most time.
                if ((onFloor >= 1f && onBulb >= 1f) || (lamp.Room != null && !IsInside(lamp.Room, plane)))
                {
                    continue;
                }

                light += lamp.Color * (Falloff(onFloor) * Mathf.Min(1f, lamp.Strength)
                    + Falloff(onBulb) * Mathf.Min(1f, lamp.Strength * (lamp.IsHanging ? 1f : HaloStrength)));
                var extra = (lamp.Strength - 1f) * BurnShare;
                if (extra > 0f)
                {
                    var core = lamp.Radius * CoreRadius;
                    var spot = lamp.IsFlash ? 0f : Falloff(onFloor / (BurnRadius * BurnRadius));
                    burn += lamp.Color * (extra * (spot + Falloff(onBulb * haloRadius * haloRadius / (core * core))));
                }
            }

            return new Color(Gain(light.r, burn.r), Gain(light.g, burn.g), Gain(light.b, burn.b), 1f);
        }

        // Each channel stops at "as painted" on its own, as in the web build: a well-lit spot shows the colours of
        // the picture, not the colour of the lamp. Only what a lamp has above full strength brightens further.
        private float Gain(float light, float burn)
        {
            return Mathf.Min(1f, light) * Mathf.Min(_settings.MaxGain, 1f / Mathf.Max(0.01f, 1f - burn));
        }

        private static float Falloff(float squaredShare)
        {
            if (squaredShare >= 1f)
            {
                return 0f;
            }

            var left = 1f - squaredShare;
            return left * left;
        }

        // A spot belongs to a room when it shows its floor or one of its walls.
        private bool IsInside(FloorOutline room, Vector2 plane)
        {
            return room.Contains(plane) || room.Contains(IsoView.UnderHeight(plane, _settings.WallHeight / 2f)) ||
                room.Contains(IsoView.UnderHeight(plane, _settings.WallHeight));
        }

        private float CornerAt(in LitRoom room, Vector2 plane)
        {
            var toWall = room.Floor.Depth(plane);
            if (toWall < 0f)
            {
                return 1f;
            }

            var layers = _settings.CornerLayers * Mathf.Clamp01(1f - toWall / _settings.CornerWidth);
            return Mathf.Pow(1f - room.CornerDark, layers);
        }
    }
}
