using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// The light of the places of SceneLight.csv for one picture: shadows on the floor, a coarse sheet that
    /// darkens and tints the surroundings, and beams of dust. A stage aims at the places it wants every
    /// frame, adds what stands around, then draws.
    /// </summary>
    public sealed class PlaceLighting
    {
        // Between the camera and the tallest solid.
        private const float NearSheet = -40f;
        private const int MaxFlickering = 2;
        private const int ShadowSteps = 10;
        private const int ShadowsPerThing = 2;
        private const float MinPersonShadow = 0.25f;
        // Lamps of a room that was just repaired come on one after the other within this time.
        private const float SwitchOnSeconds = 1.2f;
        private const float SwitchOnBlink = 0.3f;
        private const string BrokenMark = "-hong";
        private const string RepairedMark = "-da-sua";
        private static readonly Color s_emberRed = new Color32(168, 82, 44, 255);

        private static readonly int s_greyPool = Shader.PropertyToID("_NoventGreyPool");

        private readonly LightSettings _settings;
        private readonly SceneLightTable _table;
        private readonly VfxPlayer _vfx;
        private readonly LightMap _map;
        private readonly DustBeams _beams;
        private readonly PlaceBlend _places = new();
        private readonly Dictionary<string, FloorOutline> _floors = new();
        private readonly Dictionary<LightSourceDef, int> _bursts = new();
        private readonly List<ShadowCaster> _casters = new();
        private readonly List<PointLight> _extra = new();
        private readonly List<Vector2> _foot = new();
        private readonly List<Vector2> _scratch = new();
        private readonly List<Vector2> _hull = new();
        private readonly (Vector2 Way, float Dark)[] _shadows = new (Vector2, float)[ShadowsPerThing];
        private SceneLightDef _switchedOn;
        private float _switchedOnAt;

        public PlaceLighting(LightSettings settings, SceneLightTable table, VfxPlayer vfx)
        {
            _settings = settings;
            _table = table;
            _vfx = vfx;
            _map = new LightMap(settings);
            _beams = new DustBeams(settings);
        }

        /// <summary>The place lit by one pool of sun around it instead of everywhere; null = none.</summary>
        public SceneLightDef SunPool { get; set; }

        public Vector2 SunPoolCenter { get; set; }

        /// <summary>Times the lamp's own strength, for lamps that belong to something; null = all steady.</summary>
        public System.Func<LightSourceDef, float, bool, float> FollowLevel { get; set; }

        /// <summary>Parallax of a background layer lamps may be painted on; null = no such layers.</summary>
        public System.Func<string, float> LayerParallax { get; set; }

        /// <summary>Times the light of rooms, see LightSettings.RoomGain. A painted room needs 1.</summary>
        public float RoomGain { get; set; } = 1f;

        public PlaceBlend Places => _places;

        public void SetFloor(string placeId, FloorOutline floor)
        {
            _floors[placeId] = floor;
        }

        public bool HasFloor(string placeId)
        {
            return _floors.ContainsKey(placeId);
        }

        public bool TryGetFloor(string placeId, out FloorOutline floor)
        {
            return _floors.TryGetValue(placeId, out floor);
        }

        public void Aim(string placeId, float weight = 1f)
        {
            if (placeId != null && _table.TryGet(placeId, out var place))
            {
                Aim(place, weight);
            }
        }

        public void Aim(SceneLightDef place, float weight)
        {
            if (place != null && weight > 0f && _places.WeightOf(place) <= 0f && WasBroken(place))
            {
                _switchedOn = place;
                _switchedOnAt = -1f;
            }

            _places.Aim(place, weight);
        }

        /// <summary>For this frame only.</summary>
        public void AddCaster(in ShadowCaster caster)
        {
            _casters.Add(caster);
        }

        /// <summary>For this frame only: a lamp that is not in the table.</summary>
        public void AddLamp(in PointLight lamp)
        {
            _extra.Add(lamp);
        }

        /// <summary>For this frame only: the lamp on a helmet, reaching ahead of the person.</summary>
        public void AddHeadlamp(Vector2 position, Vector2 facing)
        {
            for (var i = 0; i < _settings.Headlamp.Length; i++)
            {
                var pool = _settings.Headlamp[i];
                AddLamp(new PointLight
                {
                    Position = position + facing * pool.x, Radius = pool.y, Strength = pool.z, Color = _settings.HeadlampColor,
                    IsFloorOnly = true
                });
            }
        }

        /// <param name="ground">Shadows, over the floor and under what stands on it.</param>
        /// <param name="sheet">Multiplied over the surroundings.</param>
        /// <param name="glow">Added over them.</param>
        public void Draw(in ViewWindow window, float time, float deltaTime, bool isNight, IViewComfort comfort,
            ShapeBatch ground, ShapeBatch sheet, ShapeBatch glow)
        {
            _map.Rooms.Clear();
            _map.Lights.Clear();
            _map.Base = Color.white;
            if (comfort.HasLights)
            {
                _places.Step(deltaTime, _settings.BlendSeconds);
                Collect(window, time, isNight, comfort);
                DrawShadows(ground, window);
                DrawBeams(glow, window, time, comfort);
            }
            else
            {
                // Coming back, the light is there at once.
                _places.Clear();
            }

            SetGreyPool(comfort.HasLights);
            DrawSheet(sheet, window, comfort);
            _casters.Clear();
            _extra.Clear();
        }

        /// <summary>Which way and how strongly the main lamp shines on something standing here.</summary>
        public bool TryFindMainLight(Vector2 position, out Vector2 toLamp, out Color color, out float strength)
        {
            toLamp = Vector2.zero;
            color = Color.white;
            strength = 0f;
            for (var i = 0; i < _places.Count; i++)
            {
                var place = _places.Get(i, out var share);
                if (place.HasSun)
                {
                    toLamp = -place.SunDirection;
                    color = _settings.SunColor;
                    strength = _settings.SunRim * share;
                    return true;
                }

                foreach (var lamp in place.Sources)
                {
                    var offset = lamp.Position - position;
                    var reach = offset.magnitude / lamp.Radius;
                    var shine = Mathf.Min(1f, 1.3f * (1f - reach * reach)) * share;
                    if (lamp.ShadowStrength > 0f && reach < 1f && shine > strength)
                    {
                        toLamp = offset.normalized;
                        color = lamp.Color;
                        strength = shine;
                    }
                }
            }

            return strength > 0f;
        }

        public void Clear()
        {
            _places.Clear();
            _floors.Clear();
            _bursts.Clear();
            _casters.Clear();
            _extra.Clear();
            _switchedOn = null;
            Shader.SetGlobalVector(s_greyPool, Vector4.zero);
        }

        // Repaired under the player's eyes, not seen for the first time.
        private bool WasBroken(SceneLightDef place)
        {
            if (!place.Id.EndsWith(RepairedMark, System.StringComparison.Ordinal))
            {
                return false;
            }

            var broken = place.Id.Substring(0, place.Id.Length - RepairedMark.Length) + BrokenMark;
            return _table.TryGet(broken, out var before) && _places.WeightOf(before) > 0.5f;
        }

        private void Collect(in ViewWindow window, float time, bool isNight, IViewComfort comfort)
        {
            if (_switchedOn != null && _switchedOnAt < 0f)
            {
                _switchedOnAt = time;
            }

            var around = Color.black;
            for (var i = 0; i < _places.Count; i++)
            {
                var place = _places.Get(i, out var share);
                var night = isNight && place.HasSun ? 1f : 0f;
                var ambient = place.Ambient * (1f - _settings.NightDark * night);
                _floors.TryGetValue(place.Id, out var floor);
                ambient *= floor != null ? RoomGain : 1f;
                // Out in the belt the sun is everywhere; at Ember it is one pool around the station.
                var outside = floor != null ? place.OutsideAmbient * RoomGain
                    : place == SunPool ? ambient : ambient + place.SunStrength;
                around += LightMap.Tone(place.AmbientColor, outside) * share;
                if (floor != null)
                {
                    _map.Rooms.Add(new LitRoom
                    {
                        Floor = floor, Ambient = LightMap.Tone(place.AmbientColor, ambient), CornerDark = place.CornerDark, Weight = share
                    });
                }
                else if (place == SunPool && place.SunRadius > 0f)
                {
                    _map.Lights.Add(new PointLight
                    {
                        Position = SunPoolCenter, Radius = place.SunRadius, Color = _settings.SunColor,
                        Strength = (place.SunStrength + place.Ambient - place.OutsideAmbient) * share
                    });
                }

                AddLamps(place, share * (1f + _settings.NightLampGain * night), floor, window, time, comfort);
            }

            _map.Base = _places.Count > 0 ? around : Color.white;
            _map.Lights.AddRange(_extra);
            for (var i = 0; i < _vfx.LightCount; i++)
            {
                ref readonly var flash = ref _vfx.Light(i);
                _map.Lights.Add(new PointLight
                {
                    Position = flash.Position.ToPlane(), Height = flash.Position.y, Radius = flash.Radius, Color = flash.Color,
                    Strength = flash.Strength
                });
            }
        }

        private void AddLamps(SceneLightDef place, float share, FloorOutline room, in ViewWindow window, float time, IViewComfort comfort)
        {
            var flickering = 0;
            for (var i = 0; i < place.Sources.Count; i++)
            {
                var lamp = place.Sources[i];
                var position = lamp.Position;
                if (lamp.LayerId != null && place.HasAnchor && LayerParallax != null)
                {
                    // Painted on a background layer, so it slides with that layer.
                    position += (window.Focus - place.Anchor) * (1f - LayerParallax(lamp.LayerId));
                }

                if (!window.Contains(position, lamp.Radius))
                {
                    continue;
                }

                // Many lamps failing at once only confuse the eye.
                var isSteady = comfort.IsFlickerReduced ||
                    (lamp.Flicker.Kind == LightFlickerKind.Flicker && ++flickering > MaxFlickering);
                var level = isSteady ? FlickerMath.Steady(lamp.Flicker) : LevelOf(lamp, position, time);
                var color = lamp.Color;
                if (lamp.Flicker.Kind == LightFlickerKind.Dying && color.r > color.b)
                {
                    color = Color.Lerp(color, s_emberRed, (1f - level) * 0.4f);
                }

                level *= SwitchOnLevel(place, i, time, comfort.IsFlickerReduced);
                if (lamp.Follow != null && FollowLevel != null)
                {
                    level *= FollowLevel(lamp, time, isSteady);
                }

                if (level > 0f)
                {
                    _map.Lights.Add(new PointLight
                    {
                        Position = position, Height = lamp.Height, Radius = lamp.Radius, Color = color,
                        Strength = lamp.Strength * level * share, Room = room
                    });
                }
            }
        }

        // Each lamp blinks once and then stays.
        private float SwitchOnLevel(SceneLightDef place, int index, float time, bool isCalm)
        {
            if (place != _switchedOn)
            {
                return 1f;
            }

            var age = time - _switchedOnAt - index * SwitchOnSeconds / place.Sources.Count;
            return age >= SwitchOnBlink ? 1f : age <= 0f ? 0f : isCalm ? age / SwitchOnBlink : age < 0.1f ? 0.7f : age < 0.16f ? 0.2f : 1f;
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
                _vfx.Emit(VfxEvents.LightSpark, null, null, bulb, bulb, fall);
            }

            return level;
        }

        // Only where there is a floor to fall on: rooms and the landing at Ember.
        private void DrawShadows(ShapeBatch ground, in ViewWindow window)
        {
            var weight = 0f;
            for (var i = 0; i < _places.Count; i++)
            {
                var place = _places.Get(i, out var share);
                weight += _floors.ContainsKey(place.Id) || place == SunPool ? share : 0f;
            }

            if (weight <= 0f)
            {
                return;
            }

            foreach (var caster in _casters)
            {
                if (window.Contains(caster.Position, caster.Height + 4f))
                {
                    DrawShadow(ground, caster, weight);
                }
            }
        }

        private void DrawShadow(ShapeBatch ground, in ShadowCaster caster, float weight)
        {
            FindShadows(caster);
            ShadowMath.Foot(caster, 0f, _foot);
            foreach (var (way, dark) in _shadows)
            {
                if (dark <= 0f)
                {
                    continue;
                }

                // Laid over each other the steps fade out towards the tip.
                var step = _settings.ShadowColor;
                step.a = (1f - Mathf.Pow(1f - Mathf.Min(0.92f, dark), 1.7f / ShadowSteps)) * weight;
                for (var i = ShadowSteps; i > 0; i--)
                {
                    ShadowMath.Sweep(_foot, way * (i / (float)ShadowSteps), _scratch, _hull);
                    ground.AddGroundShape(_hull, step);
                }
            }

            // Always there, so nothing seems to float.
            foreach (var contact in _settings.ContactShadows)
            {
                var color = _settings.ShadowColor;
                color.a = contact.y * weight;
                ShadowMath.Foot(caster, contact.x, _foot);
                ground.AddGroundShape(_foot, color);
            }
        }

        // The strongest few.
        private void FindShadows(in ShadowCaster caster)
        {
            System.Array.Clear(_shadows, 0, _shadows.Length);
            for (var i = 0; i < _places.Count; i++)
            {
                var place = _places.Get(i, out var share);
                if (place.HasSun)
                {
                    if (place == SunPool)
                    {
                        Offer(caster, place, place.SunDirection * ShadowMath.SunLength(caster, place.ShadowPerHeight), place.SunShadow, share);
                    }

                    continue;
                }

                foreach (var lamp in place.Sources)
                {
                    if (lamp.ShadowStrength > 0f && ShadowMath.TryByLamp(caster, lamp.Position, lamp.Radius, lamp.ShadowStrength,
                        place.ShadowPerHeight, out var way, out var dark))
                    {
                        Offer(caster, place, way, dark, share);
                    }
                }
            }
        }

        private void Offer(in ShadowCaster caster, SceneLightDef place, Vector2 way, float dark, float share)
        {
            dark = (caster.IsPerson ? Mathf.Max(dark, MinPersonShadow) * place.PlayerShadow : dark) * share;
            for (var i = 0; i < _shadows.Length; i++)
            {
                if (dark > _shadows[i].Dark)
                {
                    (_shadows[i], (way, dark)) = ((way, dark), _shadows[i]);
                }
            }
        }

        private void DrawBeams(ShapeBatch glow, in ViewWindow window, float time, IViewComfort comfort)
        {
            var clock = comfort.IsMotionReduced ? 0f : time;
            for (var i = 0; i < _places.Count; i++)
            {
                var place = _places.Get(i, out var share);
                if (place.DustBeam <= 0f)
                {
                    continue;
                }

                if (place == SunPool)
                {
                    _beams.Sun(glow, SunPoolCenter, place.SunDirection, place.DustBeam * share, clock);
                }
                else if (_floors.TryGetValue(place.Id, out var floor))
                {
                    foreach (var lamp in place.Sources)
                    {
                        if (lamp.ShadowStrength > 0f && window.Contains(lamp.Position, lamp.Radius))
                        {
                            var level = comfort.IsFlickerReduced
                                ? FlickerMath.Steady(lamp.Flicker)
                                : FlickerMath.Level(lamp.Flicker, lamp.Seed, lamp.IsMain, time, out _);
                            _beams.Lamp(glow, lamp, floor.Middle, Mathf.Min(1f, level), place.DustBeam * share, clock);
                            break;
                        }
                    }
                }
            }
        }

        // One at a time: no place has two that matter.
        private void SetGreyPool(bool hasLights)
        {
            var pool = Vector4.zero;
            for (var i = 0; i < _places.Count && hasLights; i++)
            {
                var place = _places.Get(i, out var share);
                foreach (var lamp in place.Sources)
                {
                    if (lamp.Desaturate * share > pool.w)
                    {
                        pool = new Vector4(lamp.Position.x, lamp.Position.y, lamp.Radius, lamp.Desaturate * share);
                    }
                }
            }

            Shader.SetGlobalVector(s_greyPool, pool);
        }

        private void DrawSheet(ShapeBatch sheet, in ViewWindow window, IViewComfort comfort)
        {
            var brightness = comfort.Brightness;
            if (!comfort.HasLights && brightness == 1f)
            {
                return;
            }

            var half = window.HalfView + Vector2.one;
            var columns = Mathf.CeilToInt(half.x * 2f / _settings.CellSize);
            var rows = Mathf.CeilToInt(half.y * 2f / _settings.CellSize);
            var center = IsoView.PushBack(window.Focus.ToWorld(), NearSheet);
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
