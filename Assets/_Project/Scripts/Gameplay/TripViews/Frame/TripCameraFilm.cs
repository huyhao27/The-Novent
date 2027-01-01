using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Shared.Worlds;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Converts local expedition observations into shots. No commands or shared state originate here.</summary>
    public sealed class TripCameraFilm
    {
        private const string CinderMark = "LM-CINDER";
        private const string AirlockMark = "LM-AIRLOCK";
        private const string PlacePrefix = "PLACE:";
        private const string CinderTitle = "Station Cinder";
        private static string s_lastWorld;
        private static float s_lastFilmAt = float.NegativeInfinity;

        private readonly TripContracts _game;
        private readonly TripCameraTarget _target;
        private readonly ICameraFilm _film;
        private readonly PaintedLibrary _paintings;
        private readonly string _seenPrefix;
        private readonly HashSet<string> _seen = new();
        private Vector2? _lastFall;
        private bool _wasPlaying;
        private int _lastHitFrame = -1;

        public TripCameraFilm(TripContracts game, TripCameraTarget target, ICameraFilm film, PaintedLibrary paintings)
        {
            _game = game;
            _target = target;
            _film = film;
            _paintings = paintings;
            var session = Services.Get<INetSession>();
            var slot = Services.TryGet<IWorldLibrary>(out var worlds) ? worlds.Current?.Slot : null;
            var profile = (session as IPlayerProfiles)?.ProfileOf(session.LocalPlayer) ?? session.LocalPlayer.ToString();
            _seenPrefix = $"novent.camera-film.{profile}.{slot}.{session.WorldSeed}.";
            if (s_lastWorld != _seenPrefix)
            {
                s_lastWorld = _seenPrefix;
                s_lastFilmAt = float.NegativeInfinity;
            }
            _lastFall = game.Creatures.BossFall;
        }

        public void Step(float seconds)
        {
            if (_wasPlaying && !_film.IsPlaying)
            {
                s_lastFilmAt = Time.unscaledTime;
            }
            _wasPlaying = _film.IsPlaying;

            var fall = _game.Creatures.BossFall;
            var justFell = fall.HasValue && !_lastFall.HasValue;
            _lastFall = fall;

            var player = _target.LocalOutside;
            if (!CanWatch(player != null, ViewComfort.Current.IsMotionReduced,
                player?.Oxygen ?? 0f, player?.MaxOxygen ?? 0f, player?.OxygenWarningRatio ?? 0f))
            {
                if (player == null || ViewComfort.Current.IsMotionReduced)
                {
                    _film.Interrupt();
                }
                else if (_film.IsPlaying)
                {
                    _film.Interrupt(true);
                }
                else
                {
                    _film.WatchPlace(null, null, default, default, 0f);
                }
                return;
            }
            if (TripCut.Playing.HasValue || _lastHitFrame == Time.frameCount)
            {
                return;
            }

            var scene = _game.Map.Current;
            var hasFlightInput = _game.Input == null || _game.Input.Context == InputContext.Flight;
            if (justFell && scene.Id == SceneIds.Cinder && hasFlightInput && BossFilmLanding.IsInArena(scene, player.Position))
            {
                _film.ShowBossFall(fall.Value, player.Position, scene);
                _wasPlaying = _film.IsPlaying;
                return;
            }

            var canDiscover = !_film.IsPlaying && scene.Id == SceneIds.Belt && hasFlightInput
                && Time.unscaledTime - s_lastFilmAt >= _film.PlaceCooldown
                && IsQuiet(player.Position, _game.Creatures.Active, _film.ChaseRange);
            MapMark mark = null;
            Vector2 point = default;
            if (canDiscover)
            {
                mark = FindPlace(scene, player.Position, out point);
            }

            var isPictureReady = mark != null && IsBeltPictureReady();
            if (_film.WatchPlace(mark?.Id, mark?.Id == CinderMark ? CinderTitle : null, point, player.Position, seconds, isPictureReady))
            {
                _seen.Add(mark.Id);
                PlayerPrefs.SetInt(_seenPrefix + mark.Id, 1);
                PlayerPrefs.Save();
                _wasPlaying = true;
            }
        }

        public void Hit(PlayerId player)
        {
            if (IsLocalFlyer(_target.LocalOutside, player))
            {
                _lastHitFrame = Time.frameCount;
                if (_film.IsPlaying)
                {
                    _film.Interrupt(true);
                }
                else
                {
                    _film.WatchPlace(null, null, default, default, 0f);
                }
            }
        }

        public void Leave()
        {
            if (_wasPlaying)
            {
                s_lastFilmAt = Time.unscaledTime;
            }
            _wasPlaying = false;
            _lastFall = _game.Creatures.BossFall;
            _film.Interrupt();
        }

        public static bool IsLocalFlyer(IFlyer localOutside, PlayerId player) =>
            localOutside != null && localOutside.Owner == player;

        public static bool CanWatch(bool isOutside, bool isMotionReduced, float oxygen, float maximum, float lowShare)
        {
            return isOutside && !isMotionReduced && oxygen > maximum * lowShare;
        }

        public static bool IsQuiet(Vector2 player, IReadOnlyList<ICreature> creatures, float range)
        {
            for (var i = 0; i < creatures.Count; i++)
            {
                var animal = creatures[i];
                if (animal.Hp > 0f && animal.IsPursuing && (animal.Position - player).sqrMagnitude <= range * range)
                {
                    return false;
                }
            }

            return true;
        }

        public static Vector2 NearestPoint(MapMark mark, Vector2 player)
        {
            var path = mark.PathEnd - mark.PathStart;
            return path.sqrMagnitude > 0f
                ? mark.PathStart + path * Mathf.Clamp01(Vector2.Dot(player - mark.PathStart, path) / path.sqrMagnitude)
                : mark.Position;
        }

        private bool IsBeltPictureReady()
        {
            var ready = true;
            foreach (var id in PaintedIds.Areas)
            {
                ready &= _paintings.IsReady(id);
            }
            return ready;
        }

        private MapMark FindPlace(MapScene scene, Vector2 player, out Vector2 point)
        {
            point = default;
            var airlock = scene.AirlockPoint;
            MapMark cinder = null;
            foreach (var mark in scene.Marks)
            {
                if (mark.Id == AirlockMark)
                {
                    airlock = mark.Position;
                }
                else if (mark.Id == CinderMark)
                {
                    cinder = mark;
                }
            }
            if (airlock.HasValue && (airlock.Value - player).sqrMagnitude <= _film.AirlockRange * _film.AirlockRange)
            {
                return null;
            }

            foreach (var mark in scene.Marks)
            {
                if (mark.Kind == "Landmark" && mark.Id.StartsWith(PlacePrefix, System.StringComparison.Ordinal)
                    && CanDiscover(mark, player, out point))
                {
                    return mark;
                }
            }

            return cinder != null && CanDiscover(cinder, player, out point) ? cinder : null;
        }

        private bool CanDiscover(MapMark mark, Vector2 player, out Vector2 point)
        {
            point = NearestPoint(mark, player);
            return (point - player).sqrMagnitude <= _film.DiscoveryRange * _film.DiscoveryRange
                && !_seen.Contains(mark.Id) && PlayerPrefs.GetInt(_seenPrefix + mark.Id) == 0;
        }
    }
}
