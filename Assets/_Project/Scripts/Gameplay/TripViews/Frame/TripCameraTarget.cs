using Novent.Core;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// The camera follows the local player where it is drawn, between two simulation steps; once they are
    /// home ahead of the crew, a player who is still out.
    /// </summary>
    public sealed class TripCameraTarget : ICameraTarget
    {
        private readonly TripContracts _game;
        private readonly CombatViewSettings _settings;

        // Looked up on first use: the camera rig may register them after this is made.
        private IGameInput _input;
        private IAimProjector _projector;
        private Vector2 _last;

        public TripCameraTarget(TripContracts game, CombatViewSettings settings)
        {
            _game = game;
            _settings = settings;
            _last = game.Map.Current.Spawn;
        }

        public Vector2 Position
        {
            get
            {
                var flyer = Watched ?? _game.Flyers.Local;
                if (flyer != null)
                {
                    _last = Vector2.LerpUnclamped(flyer.PreviousPosition, flyer.Position, _game.Simulation.InterpolationAlpha);
                }
                return _last;
            }
        }

        public Vector2 LookAhead
        {
            get
            {
                if (ViewComfort.Current.IsMotionReduced || Watched != null)
                {
                    return Vector2.zero;
                }
                var slide = SlideToAim();
                return slide != Vector2.zero ? slide : LeanToStation();
            }
        }

        // Null while the local player is still out.
        private IFlyer Watched
        {
            get
            {
                var local = _game.Flyers.Local;
                if (local == null || !_game.Expedition.IsHome(local.Owner))
                {
                    return null;
                }
                var all = _game.Flyers.All;
                for (var i = 0; i < all.Count; i++)
                {
                    if (!_game.Expedition.IsHome(all[i].Owner))
                    {
                        return all[i];
                    }
                }
                return null;
            }
        }

        private Vector2 SlideToAim()
        {
            var belt = _game.Gear.Belt;
            if (belt == null ||
                (_input == null && !Services.TryGet(out _input)) || _input.Context != InputContext.Flight ||
                (_projector == null && !Services.TryGet(out _projector)) ||
                !_projector.TryGetPointerOnPlane(_input.PointerPosition, out var pointer))
            {
                return Vector2.zero;
            }
            return AimSlide.Of(
                pointer - Position, pointer - _game.Camera.Focus, _game.Camera.HalfView,
                belt.Range + _settings.ReachMargin, _settings.MaxLookAhead);
        }

        private Vector2 LeanToStation()
        {
            var scene = _game.Map.Current;
            return scene?.ReturnArea is Rect airlock
                ? CameraLimits.LeanToStation(Vector2.Distance(Position, airlock.center), _settings)
                : Vector2.zero;
        }
    }
}
