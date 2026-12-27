using System;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Tells the camera about the creature in the local player's beam.</summary>
    public sealed class CaptureCameraView : TripView
    {
        private string _heldId;
        private bool _isCaught;

        public CaptureCameraView(TripViewKit kit)
            : base(kit)
        {
            EventBus<CreatureCapturedEvent>.Subscribe(HandleCaptured);
        }

        public override void Refresh(in TripFrame frame)
        {
            var belt = Kit.Game.Gear.Belt;
            if (belt != null && belt.IsBeamActive && belt.BeamTargetId != null
                && Kit.Game.Creatures.TryGet(belt.BeamTargetId, out var creature))
            {
                _heldId = creature.Id;
                _isCaught = false;
                var position = Vector2.LerpUnclamped(creature.PreviousPosition, creature.Position, frame.Alpha);
                Kit.Game.Camera.Hold(new CaptureShot(creature.Id, Kit.LocalPosition, position, belt.CaptureProgress, belt.IsBeamSlipping,
                    CaptureThreat.IsNear(Kit.Game.Creatures.Active, creature.Id, frame.Window.Focus, frame.Window.HalfView)));
                return;
            }

            if (_heldId != null)
            {
                Kit.Game.Camera.LetGo(_isCaught);
                _heldId = null;
            }
        }

        public override void Dispose()
        {
            EventBus<CreatureCapturedEvent>.Unsubscribe(HandleCaptured);
        }

        protected override void OnLeave()
        {
            _heldId = null;
            _isCaught = false;
        }

        private void HandleCaptured(CreatureCapturedEvent e)
        {
            _isCaught |= _heldId != null && string.Equals(e.CreatureId, _heldId, StringComparison.Ordinal);
        }
    }
}
