using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Gear;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>What the tools do: aim line, target ring, capture progress and recoil. ToolEffectsView shows the rest.</summary>
    public sealed class ToolView : TripView
    {
        private const float TargetHeight = 0.35f;
        private const float RangeRingAlpha = 0.12f;
        private readonly ToolLooks _looks;
        private readonly TargetFinder _targets;
        public ToolView(TripViewKit kit)
            : base(kit)
        {
            _looks = new ToolLooks(kit.Game.Content);
            _targets = new TargetFinder(kit.Game);
            EventBus<ToolFiredEvent>.Subscribe(HandleFired);
        }

        public override void Refresh(in TripFrame frame)
        {
            var belt = Kit.Game.Gear.Belt;
            if (belt != null && belt.ActiveToolId != null && Kit.Game.Flyers.Local != null)
            {
                DrawAim(belt);
                DrawTarget(belt);
                DrawCapture(belt);
            }
        }

        public override void Dispose()
        {
            EventBus<ToolFiredEvent>.Unsubscribe(HandleFired);
        }

        private void DrawAim(IToolbelt belt)
        {
            var settings = Kit.Settings.Combat;
            var color = _looks.Of(belt.ActiveToolId).Color;
            if (belt.IsBeamActive)
            {
                return;
            }
            var reach = Scene.Geometry.RayDistance(Kit.LocalPosition, belt.Aim, belt.Range);
            var end = (Kit.LocalPosition + belt.Aim * reach).ToWorld(TargetHeight);
            color.a = settings.AimAlpha;
            Kit.Shapes.AddTopLine(Kit.Muzzle, end, settings.AimWidth, color);
            if (belt.Range <= settings.LongRange)
            {
                color.a = RangeRingAlpha;
                Kit.Shapes.AddGroundRing(Kit.LocalPosition, belt.Range, settings.AimWidth, color);
            }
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
        private void DrawCapture(IToolbelt belt)
        {
            if (!belt.IsBeamActive || belt.CaptureProgress <= 0f || !_targets.TryFind(belt.BeamTargetId, out var position, out var radius))
            {
                return;
            }
            var settings = Kit.Settings.Combat;
            var color = belt.IsBeamSlipping ? Kit.Settings.Colors.Slipping : _looks.Of(belt.ActiveToolId).Color;
            Kit.Shapes.AddTopArc(position, radius + settings.TargetRingPadding * 2f, belt.CaptureProgress, settings.CaptureRingWidth, color);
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
