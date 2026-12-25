using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Lays the light of the place over the surroundings as one coarse sheet, coloured per corner. People,
    /// animals and things to take are drawn after it and keep their brightness.
    /// </summary>
    public sealed class LightView : TripView
    {
        private const string Mooring = "BEN-EMBER";
        // Between the camera and the tallest solid.
        private const float NearSheet = -40f;
        private const int MaxFlickering = 2;
        private const float MinShadow = 0.25f;

        private readonly LightMap _map;
        private readonly PlaceBlend _places = new();
        private readonly Dictionary<string, Rect> _floors = new();
        private readonly Dictionary<LightSourceDef, int> _bursts = new();
        private readonly SceneLightDef _mooring;

        public LightView(TripViewKit kit)
            : base(kit)
        {
            _map = new LightMap(kit.Settings.Light);
            kit.Lights.TryGet(Mooring, out _mooring);
        }

        public override void Refresh(in TripFrame frame)
        {
            _map.Rooms.Clear();
            _map.Lights.Clear();
            _map.Base = Color.white;
            if (Kit.Comfort.HasLights)
            {
                ChoosePlaces();
                _places.Step(frame.DeltaTime, Kit.Settings.Light.BlendSeconds);
                Collect(frame);
                DrawShadow();
            }

            DrawSheet(frame.Window);
        }

        protected override void OnEnter()
        {
            foreach (var zone in Scene.Zones)
            {
                var min = zone.Outline[0];
                var max = zone.Outline[0];
                foreach (var corner in zone.Outline)
                {
                    min = Vector2.Min(min, corner);
                    max = Vector2.Max(max, corner);
                }

                _floors[zone.Id] = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
        }

        protected override void OnLeave()
        {
            _places.Clear();
            _floors.Clear();
            _bursts.Clear();
        }

        private void ChoosePlaces()
        {
            var here = Kit.LocalPosition;
            if (Scene.Id == SceneIds.Belt)
            {
                var fade = Kit.Settings.Light.MooringFade;
                var atHome = _mooring == null
                    ? 0f
                    : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fade.x, fade.y, (here - Kit.Space.Home).magnitude));
                _places.Aim(_mooring, atHome);
                _places.Aim(Kit.Space.Zones.LightAt(here), 1f - atHome);
                return;
            }

            for (var i = 0; i < Scene.Zones.Count; i++)
            {
                var zone = Scene.Zones[i];
                if (_floors[zone.Id].Contains(here) && Kit.Lights.TryGet(zone.Id, out var room))
                {
                    _places.Aim(room, 1f);
                    return;
                }
            }

            // Between two rooms, in a doorway: keep what is lit.
            if (_places.Count > 0)
            {
                _places.Aim(_places.Get(0, out _), 1f);
            }
        }

        private void Collect(in TripFrame frame)
        {
            var settings = Kit.Settings.Light;
            var around = Color.black;
            for (var i = 0; i < _places.Count; i++)
            {
                var place = _places.Get(i, out var share);
                var night = Kit.IsNight && place.HasSun ? 1f : 0f;
                var ambient = place.Ambient * (1f - settings.NightDark * night);
                var isRoom = _floors.TryGetValue(place.Id, out var floor);
                ambient *= isRoom ? settings.RoomGain : 1f;
                // Out in the belt the sun is everywhere; at Ember it is one pool around the station.
                var outside = isRoom ? place.OutsideAmbient * settings.RoomGain : place == _mooring ? ambient : ambient + place.SunStrength;
                around += LightMap.Tone(place.AmbientColor, outside) * share;
                if (isRoom)
                {
                    _map.Rooms.Add(new LitRoom
                    {
                        Floor = floor, Ambient = LightMap.Tone(place.AmbientColor, ambient), CornerDark = place.CornerDark, Weight = share
                    });
                }
                else if (place == _mooring)
                {
                    AddSun(place, Kit.Space.Home, share);
                }

                AddLamps(place, share * (1f + settings.NightLampGain * night), isRoom ? floor : (Rect?)null, frame);
            }

            _map.Base = _places.Count > 0 ? around : Color.white;
            for (var i = 0; i < Kit.Vfx.LightCount; i++)
            {
                ref readonly var flash = ref Kit.Vfx.Light(i);
                _map.Lights.Add(new PointLight
                {
                    Position = flash.Position.ToPlane(), Height = flash.Position.y, Radius = flash.Radius, Color = flash.Color,
                    Strength = flash.Strength
                });
            }
        }

        private void AddSun(SceneLightDef place, Vector2 home, float share)
        {
            if (place.SunRadius > 0f)
            {
                _map.Lights.Add(new PointLight
                {
                    Position = home, Height = 0f, Radius = place.SunRadius, Color = Kit.Settings.Light.SunColor,
                    Strength = (place.SunStrength + place.Ambient - place.OutsideAmbient) * share
                });
            }
        }

        private void AddLamps(SceneLightDef place, float share, Rect? room, in TripFrame frame)
        {
            var flickering = 0;
            for (var i = 0; i < place.Sources.Count; i++)
            {
                var lamp = place.Sources[i];
                var position = lamp.Position;
                if (lamp.LayerId != null && place.HasAnchor)
                {
                    // Painted on a background layer, so it slides with that layer.
                    position += (frame.Window.Focus - place.Anchor) * (1f - Kit.Layers.Of(lamp.LayerId).Parallax);
                }

                if (!frame.Window.Contains(position, lamp.Radius))
                {
                    continue;
                }

                // Many lamps failing at once only confuse the eye.
                var isSteady = Kit.Comfort.IsFlickerReduced ||
                    (lamp.Flicker.Kind == LightFlickerKind.Flicker && ++flickering > MaxFlickering);
                var level = isSteady ? FlickerMath.Steady(lamp.Flicker) : LevelOf(lamp, position, frame.Time);
                if (lamp.Follow != null)
                {
                    level *= BossLamps.Level(lamp.Follow, Kit.Game.Creatures, frame.Time, isSteady);
                }

                if (level > 0f)
                {
                    _map.Lights.Add(new PointLight
                    {
                        Position = position, Height = lamp.Height, Radius = lamp.Radius, Color = lamp.Color,
                        Strength = lamp.Strength * level * share, Room = room
                    });
                }
            }
        }

        private float LevelOf(LightSourceDef lamp, Vector2 position, float time)
        {
            var level = FlickerMath.Level(lamp.Flicker, lamp.Seed, lamp.IsMain, time, out var burst);
            if (burst != FlickerMath.NoBurst && (!_bursts.TryGetValue(lamp, out var last) || last != burst))
            {
                const float FallSpeed = -1.8f;
                _bursts[lamp] = burst;
                var fall = VfxArgs.Default;
                fall.Rise = FallSpeed;
                var bulb = position.ToWorld(lamp.Height);
                Kit.Vfx.Emit(VfxEvents.LightSpark, null, null, bulb, bulb, fall);
            }

            return level;
        }

        // Only where there is a floor to fall on: rooms and the landing at Ember.
        private void DrawShadow()
        {
            var settings = Kit.Settings.Light;
            var feet = Kit.LocalPosition;
            for (var i = 0; i < _places.Count; i++)
            {
                var place = _places.Get(i, out var share);
                if (!_floors.ContainsKey(place.Id) && place != _mooring)
                {
                    continue;
                }

                var contact = settings.ShadowColor;
                contact.a = settings.ContactShadow * share;
                Kit.Haze.AddSoftEllipse(feet.ToWorld(ShapeBatch.GroundHeight),
                    new Vector2(settings.ShadowWidth, settings.ShadowWidth * IsoView.Squash), 0f, contact);
                if (TryFindCaster(place, feet, out var away, out var strength))
                {
                    var shadow = settings.ShadowColor;
                    shadow.a = Mathf.Max(strength, MinShadow) * place.PlayerShadow * share;
                    Kit.Haze.AddGroundTrail(feet, feet + away * settings.ShadowLength, settings.ShadowWidth, settings.ShadowWidth * 0.7f, shadow);
                }
            }
        }

        private static bool TryFindCaster(SceneLightDef place, Vector2 feet, out Vector2 away, out float strength)
        {
            away = place.SunDirection;
            strength = place.SunShadow;
            if (place.HasSun)
            {
                return true;
            }

            strength = 0f;
            for (var i = 0; i < place.Sources.Count; i++)
            {
                var lamp = place.Sources[i];
                var offset = feet - lamp.Position;
                var distance = offset.magnitude;
                var reach = distance / lamp.Radius;
                var dark = lamp.ShadowStrength * (1f - reach * reach);
                if (reach < 1f && distance > 0.01f && dark > strength)
                {
                    strength = dark;
                    away = offset / distance;
                }
            }

            return strength > 0f;
        }

        private void DrawSheet(in ViewWindow window)
        {
            var brightness = Kit.Comfort.Brightness;
            if (!Kit.Comfort.HasLights && brightness >= 1f)
            {
                return;
            }

            var settings = Kit.Settings.Light;
            var half = window.HalfView + Vector2.one;
            var columns = Mathf.CeilToInt(half.x * 2f / settings.CellSize);
            var rows = Mathf.CeilToInt(half.y * 2f / settings.CellSize);
            var center = IsoView.PushBack(window.Focus.ToWorld(), NearSheet);
            var sheet = Kit.LightSheet;
            var first = sheet.Vertices.Count;
            for (var row = 0; row <= rows; row++)
            {
                for (var column = 0; column <= columns; column++)
                {
                    var screen = new Vector2(
                        Mathf.Lerp(-half.x, half.x, column / (float)columns), Mathf.Lerp(-half.y, half.y, row / (float)rows));
                    var plane = window.Focus + IsoView.PlaneRight * screen.x + IsoView.PlaneAway * (screen.y / IsoView.Squash);
                    sheet.AddPoint(
                        center + IsoView.Right * screen.x + IsoView.Up * screen.y,
                        LightVeil.Of(_map.At(plane) * brightness));
                }
            }

            sheet.AddGridTriangles(first, columns, rows);
        }
    }
}
