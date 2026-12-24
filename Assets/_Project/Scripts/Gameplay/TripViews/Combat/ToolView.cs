using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Gear;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>What the tools do: aim line, target ring, capture progress, beam, shots and their recoil.</summary>
    public sealed class ToolView : TripView
    {
        private const float TargetHeight = 0.35f;
        private const float GlowWidth = 2.6f;
        private const float GlowAlpha = 0.25f;
        private const float CoreWidth = 0.4f;
        private const float RangeRingAlpha = 0.12f;
        private const float SparkSeconds = 0.05f;
        private const int SparksPerBeat = 2;
        private const int MuzzleSparks = 6;

        private readonly List<Tracer> _tracers = new();
        private readonly ToolLooks _looks;
        private readonly TargetFinder _targets;
        private float _untilSparks;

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
                DrawBeam(belt, frame);
            }
            DrawTracers(frame);
        }

        public override void Dispose()
        {
            EventBus<ToolFiredEvent>.Unsubscribe(HandleFired);
        }

        protected override void OnLeave()
        {
            _tracers.Clear();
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

        private void DrawBeam(IToolbelt belt, in TripFrame frame)
        {
            if (!belt.IsBeamActive || !_targets.TryFind(belt.BeamTargetId, out var position, out var radius))
            {
                return;
            }
            var settings = Kit.Settings.Combat;
            var color = belt.IsBeamSlipping ? Kit.Settings.Colors.Slipping : _looks.Of(belt.ActiveToolId).Color;
            var end = position.ToWorld(TargetHeight);
            DrawRay(Kit.Muzzle, end, settings.BeamWidth, color);
            if (belt.CaptureProgress > 0f)
            {
                Kit.Shapes.AddTopArc(position, radius + settings.TargetRingPadding * 2f, belt.CaptureProgress, settings.CaptureRingWidth, color);
            }

            _untilSparks -= frame.DeltaTime;
            if (_untilSparks <= 0f && !Kit.Game.Creatures.TryGet(belt.BeamTargetId, out _))
            {
                _untilSparks = SparkSeconds;
                Kit.Sparks.Burst(end, SparksPerBeat, 2.5f, 0.07f, 0.35f, color);
            }
        }

        private void DrawTracers(in TripFrame frame)
        {
            for (var i = _tracers.Count - 1; i >= 0; i--)
            {
                var tracer = _tracers[i];
                tracer.Left -= frame.DeltaTime;
                if (tracer.Left <= 0f)
                {
                    _tracers.RemoveAt(i);
                    continue;
                }
                _tracers[i] = tracer;
                var color = tracer.Color;
                color.a = tracer.Left / Kit.Settings.Combat.TracerSeconds;
                DrawRay(tracer.From, tracer.To, Kit.Settings.Combat.TracerWidth, color);
            }
        }

        private void DrawRay(Vector3 from, Vector3 to, float width, Color color)
        {
            var glow = color;
            glow.a *= GlowAlpha;
            Kit.Shapes.AddTopLine(from, to, width * GlowWidth, glow);
            Kit.Shapes.AddTopLine(from, to, width, color);
            Kit.Shapes.AddTopLine(from, to, width * CoreWidth, new Color(1f, 1f, 1f, color.a));
        }

        private void HandleFired(ToolFiredEvent e)
        {
            if (Scene == null)
            {
                return;
            }
            var settings = Kit.Settings.Combat;
            var look = _looks.Of(e.ToolId);
            var local = Kit.Game.Flyers.Local;
            var isLocal = local != null && local.Owner == e.Player;
            var from = isLocal ? Kit.Muzzle : (e.Origin + e.Direction * settings.ToolLength).ToWorld(settings.HandHeight);
            var to = _targets.TryFind(e.HitId, out var target, out _)
                ? target.ToWorld(TargetHeight)
                : from + e.Direction.ToWorld() * Scene.Geometry.RayDistance(e.Origin, e.Direction, settings.TracerLength);
            _tracers.Add(new Tracer { From = from, To = to, Color = look.Color, Left = settings.TracerSeconds });

            var effects = Kit.Settings.Effects;
            if (!Kit.Effects.TryPlay(effects.Muzzle, from, e.Direction, effects.Seconds))
            {
                Kit.Sparks.Spray(from, e.Direction, MuzzleSparks, 3f, 0.07f, 0.25f, look.Color);
            }
            if (isLocal)
            {
                Kit.Game.Camera.Kick(-e.Direction * look.Kick, look.KickSeconds);
                Kit.Game.Camera.Shake(look.ShakePixels / settings.PixelsPerUnit, look.ShakeSeconds);
            }
        }

        private struct Tracer
        {
            public Vector3 From;
            public Vector3 To;
            public Color Color;
            public float Left;
        }
    }
}
