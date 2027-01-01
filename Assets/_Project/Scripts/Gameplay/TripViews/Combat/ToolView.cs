using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Gear;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Target ring, capture ring and recoil. ToolEffectsView shows the rest.</summary>
    public sealed class ToolView : TripView
    {
        // Height of the held creature the ring is centred on, u.
        private const float CaptureHeight = 0.55f;

        private readonly ToolLooks _looks;
        private readonly TargetFinder _targets;
        private readonly CaptureRing _ring;
        private Vector2 _escapedAt;
        private float _escapedAge = float.PositiveInfinity;
        private float _heldRadius;

        public ToolView(TripViewKit kit)
            : base(kit)
        {
            _looks = new ToolLooks(kit.Game.Content);
            _targets = new TargetFinder(kit.Game);
            _ring = new CaptureRing(kit);
            EventBus<ToolFiredEvent>.Subscribe(HandleFired);
            EventBus<CreatureEscapedEvent>.Subscribe(HandleEscaped);
        }

        public override void Refresh(in TripFrame frame)
        {
            _ring.Hide();
            var belt = Kit.Game.Gear.Belt;
            if (_ring.DrawEscaped(_escapedAt.ToWorld(CaptureHeight), _heldRadius, _escapedAge))
            {
                _escapedAge += frame.DeltaTime;
            }
            if (belt != null && belt.ActiveToolId != null && Kit.Game.Flyers.Local != null)
            {
                // GD-209 uses the weapon ray for gun markers. Mining still has its existing node feedback.
                if (belt.IsMiningToolSelected)
                {
                    DrawTarget(belt);
                }
                DrawCapture(belt, frame.Time);
            }
        }

        protected override void OnLeave()
        {
            _ring.Hide();
            _escapedAge = float.PositiveInfinity;
        }

        public override void Dispose()
        {
            _ring.Dispose();
            EventBus<CreatureEscapedEvent>.Unsubscribe(HandleEscaped);
            EventBus<ToolFiredEvent>.Unsubscribe(HandleFired);
        }

        private void DrawTarget(IToolbelt belt)
        {
            if (!_targets.TryFind(belt.HoverTargetId, out var position, out var radius))
            {
                return;
            }
            var colors = Kit.Settings.Colors;
            Kit.Shapes.AddTopRing(position, radius + Kit.Settings.Combat.TargetRingPadding, Kit.Settings.Combat.TargetRingWidth,
                belt.HoverVerdict.IsOk ? colors.Valid : colors.Locked);
        }

        // The line itself is an effect; this is how far the catch has come.
        private void DrawCapture(IToolbelt belt, float time)
        {
            if (!belt.IsBeamActive || belt.CaptureProgress <= 0f || !_targets.TryFind(belt.BeamTargetId, out var position, out var radius))
            {
                return;
            }
            _heldRadius = radius;
            var kind = CaptureRing.KindOf(belt.IsBeamSlipping, belt.BeamGrace);
            if (_ring.Draw(kind, position.ToWorld(CaptureHeight), radius, belt.CaptureProgress, time))
            {
                return;
            }
            var settings = Kit.Settings.Combat;
            var color = belt.IsBeamSlipping ? Kit.Settings.Colors.Slipping : _looks.Of(belt.ActiveToolId).Color;
            Kit.Shapes.AddTopArc(position, radius + settings.TargetRingPadding * 2f, belt.CaptureProgress, settings.CaptureRingWidth, color);
        }

        private void HandleEscaped(CreatureEscapedEvent e)
        {
            var local = Kit.Game.Flyers.Local;
            if (Scene != null && local != null && local.Owner == e.Player)
            {
                _escapedAt = e.Position;
                _escapedAge = 0f;
            }
        }

        private void HandleFired(ToolFiredEvent e)
        {
            var local = Kit.Game.Flyers.Local;
            if (Scene == null || Kit.Comfort.IsMotionReduced || local == null || local.Owner != e.Player)
            {
                return;
            }
            var look = _looks.Of(e.ToolId);
            Kit.Game.Camera.Kick(-e.Direction * look.Kick, look.KickSeconds);
            Kit.Game.Camera.Shake(look.ShakePixels / Kit.Settings.Combat.PixelsPerUnit, look.ShakeSeconds);
        }
    }
}
