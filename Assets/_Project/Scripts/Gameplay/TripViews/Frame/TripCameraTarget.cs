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
                    !Services.TryGet<IGameInput>(out var input) || input.Context != InputContext.Flight ||
                    !Services.TryGet<IAimProjector>(out var projector) ||
                    !projector.TryGetPointerOnPlane(input.PointerPosition, out var pointer))
                {
                    return Vector2.zero;
                }
                return AimSlide.Of(pointer - _game.Camera.Focus, _game.Camera.HalfView, _settings.MaxLookAhead);
            }
        }
    }
}
