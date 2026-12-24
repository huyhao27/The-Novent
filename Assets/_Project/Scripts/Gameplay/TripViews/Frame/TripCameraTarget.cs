using Novent.Core;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Input;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The camera follows the local player where it is drawn, between two simulation steps.</summary>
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
                var flyer = _game.Flyers.Local;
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
                var belt = _game.Gear.Belt;
                if (belt == null || belt.Range <= _settings.LongRange ||
                    (_input == null && !Services.TryGet(out _input)) || _input.Context != InputContext.Flight ||
                    (_projector == null && !Services.TryGet(out _projector)) ||
                    !_projector.TryGetPointerOnPlane(_input.PointerPosition, out var pointer))
                {
                    return Vector2.zero;
                }
                return AimSlide.Of(pointer - _game.Camera.Focus, _game.Camera.HalfView, _settings.MaxLookAhead);
            }
        }
    }
}
