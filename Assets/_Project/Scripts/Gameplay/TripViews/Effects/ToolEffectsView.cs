using System;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>What tools throw out: shots, the capture line, drill and cutters, frozen animals.</summary>
    public sealed class ToolEffectsView : TripView
    {
        private const string Flesh = "Flesh";
        private const string Metal = "Metal";
        private const string Rock = "Rock";
        private const string Miss = "Miss";
        private const string Firm = "Firm";
        private const string Slip = "Slip";
        private const string EmptyNotice = "gear.no-ammo";
        private const string AsteroidKind = "Asteroid";
        private const string ShatterlineKind = "Shatterline";
        private const float WallHeight = 0.3f;
        // A hit shows on the near side of the body.
        private const float BodyFront = 0.6f;
        // Half the width of a thing being cut, u.
        private const float CutHalf = 0.4f;
        private const float DrillDepth = -0.3f;
        private const float BiteSeconds = 0.25f;
        private const float EndRange = 0.05f;

        private readonly TargetFinder _targets;
        private readonly LiveViews<string, Frozen> _frozen;
        private string _minedId;
        private float _durability;
        private float _untilBite;
        private string _heldId;
        private Vector3 _heldPlace;

        public ToolEffectsView(TripViewKit kit)
            : base(kit)
        {
            _targets = new TargetFinder(kit.Game);
            _frozen = new LiveViews<string, Frozen>(_ => new Frozen(), HandleThawed);
            EventBus<ToolFiredEvent>.Subscribe(HandleFired);
            EventBus<CreatureHitEvent>.Subscribe(HandleHit);
            EventBus<CreatureResistedEvent>.Subscribe(HandleResisted);
            EventBus<CreatureCapturedEvent>.Subscribe(HandleCaptured);
            EventBus<CreatureEscapedEvent>.Subscribe(HandleEscaped);
            EventBus<NoticePostedEvent>.Subscribe(HandleNotice);
        }

        public override void Refresh(in TripFrame frame)
        {
            var belt = Kit.Game.Gear.Belt;
            var isWorking = belt != null && belt.IsBeamActive && Kit.Game.Flyers.Local != null;
            if (isWorking && Kit.Game.Map.TryFindNode(belt.BeamTargetId, out var node))
            {
                Mine(belt, node, frame.DeltaTime);
            }
            else
            {
                _minedId = null;
                if (isWorking)
                {
                    Hold(belt, frame.DeltaTime);
                }
            }

            DrawFrozen(frame);
        }

        public override void Dispose()
        {
            EventBus<ToolFiredEvent>.Unsubscribe(HandleFired);
            EventBus<CreatureHitEvent>.Unsubscribe(HandleHit);
            EventBus<CreatureResistedEvent>.Unsubscribe(HandleResisted);
            EventBus<CreatureCapturedEvent>.Unsubscribe(HandleCaptured);
            EventBus<CreatureEscapedEvent>.Unsubscribe(HandleEscaped);
            EventBus<NoticePostedEvent>.Unsubscribe(HandleNotice);
        }

        protected override void OnLeave()
        {
            _frozen.Clear();
            _minedId = null;
            _heldId = null;
        }

        private float BodyHeight(float radius)
        {
            return Kit.Settings.Motion.CreatureHeight + radius;
        }

        private bool IsLocal(PlayerId player)
        {
            var local = Kit.Game.Flyers.Local;
            return local != null && local.Owner == player;
        }

        private void Mine(IToolbelt belt, MapNode node, float deltaTime)
        {
            var tool = belt.ActiveToolId;
            var done = node.Definition.MaxDurability > 0f ? 1f - Mathf.Clamp01(node.Durability / node.Definition.MaxDurability) : 0f;
            var way = (node.Position - Kit.LocalPosition).normalized;
            // The drill stays on the near face, a blade travels across as the cut grows.
            var depth = tool == GameIds.MiningDrill ? DrillDepth : CutHalf * (2f * done - 1f);
            var contact = (node.Position + way * depth).ToWorld(CutHalf);
            var args = VfxArgs.Default;
            args.Radius = Mathf.Max(0.1f, 2f * CutHalf * done);
            if (_minedId != node.Id)
            {
                _minedId = node.Id;
                _durability = node.Durability;
                _untilBite = BiteSeconds;
                Kit.Vfx.Emit(VfxEvents.MineStart, tool, null, Kit.Muzzle, contact, args);
            }

            Kit.Vfx.Sustain(VfxEvents.MineHold, tool, null, Kit.Muzzle, contact, deltaTime, args);
            _untilBite -= deltaTime;
            if (node.Durability < _durability && _untilBite <= 0f)
            {
                _untilBite = BiteSeconds;
                Kit.Vfx.Emit(VfxEvents.MineHit, tool, null, Kit.Muzzle, contact, args);
            }

            _durability = node.Durability;
        }

        private void Hold(IToolbelt belt, float deltaTime)
        {
            if (!_targets.TryFind(belt.BeamTargetId, out var position, out var radius))
            {
                return;
            }

            _heldId = belt.BeamTargetId;
            _heldPlace = position.ToWorld(BodyHeight(radius));
            var args = VfxArgs.Default;
            args.Tension = belt.CaptureProgress;
            args.Slack = belt.IsBeamSlipping ? Mathf.Lerp(1f, 0.35f, belt.BeamGrace) : 0f;
            Kit.Vfx.Sustain(
                VfxEvents.BeamHold, belt.ActiveToolId, belt.IsBeamSlipping ? Slip : Firm, Kit.Muzzle, _heldPlace, deltaTime, args);
        }

        private void DrawFrozen(in TripFrame frame)
        {
            _frozen.Begin();
            var creatures = Kit.Game.Creatures.Active;
            for (var i = 0; i < creatures.Count; i++)
            {
                var creature = creatures[i];
                if (creature.StasisRemaining <= 0f)
                {
                    continue;
                }

                var state = _frozen.Use(creature.Id);
                state.Age += frame.DeltaTime;
                state.Seconds = Mathf.Max(state.Seconds, creature.StasisRemaining);
                state.Remaining = creature.StasisRemaining;
                state.Place = Vector2.LerpUnclamped(creature.PreviousPosition, creature.Position, frame.Alpha)
                    .ToWorld(BodyHeight(creature.HitRadius));
                if (frame.Window.Contains(creature.Position))
                {
                    var args = VfxArgs.Default;
                    args.Radius = creature.HitRadius;
                    args.Share = state.Remaining / state.Seconds;
                    args.Age = state.Age;
                    Kit.Vfx.Sustain(VfxEvents.StasisHold, GameIds.StasisGun, null, state.Place, state.Place, frame.DeltaTime, args);
                }
            }

            _frozen.End();
        }

        private void HandleThawed(Frozen state)
        {
            // Leaving the space also lets go of them; only a time that ran out is a waking animal.
            if (Scene != null && state.Remaining <= EndRange)
            {
                Kit.Vfx.Emit(VfxEvents.StasisEnd, GameIds.StasisGun, null, state.Place);
            }
        }

        private void HandleFired(ToolFiredEvent e)
        {
            if (Scene == null)
            {
                return;
            }

            var settings = Kit.Settings.Combat;
            var isLocal = IsLocal(e.Player);
            var from = isLocal ? Kit.Muzzle : (e.Origin + e.Direction * settings.ToolLength).ToWorld(settings.HandHeight);
            var to = Goal(e, out var result);
            var effects = Kit.Settings.Effects;
            if (!Kit.Effects.TryPlay(effects.Muzzle, from, e.Direction, effects.Seconds))
            {
                var args = VfxArgs.Default;
                args.FollowsMuzzle = isLocal;
                Kit.Vfx.Emit(VfxEvents.Shot, e.ToolId, result, from, to, args);
            }
        }

        private Vector3 Goal(in ToolFiredEvent e, out string result)
        {
            if (_targets.TryFind(e.HitId, out var target, out var radius))
            {
                var isShell = e.HitId.StartsWith(GameIds.Boss, StringComparison.Ordinal) &&
                    !(e.HitId == GameIds.Boss && Kit.Game.Creatures.Boss is { IsCoreOpen: true });
                result = isShell ? Metal : Flesh;
                return (target - e.Direction * (radius * BodyFront)).ToWorld(BodyHeight(radius));
            }

            var range = Kit.Game.Gear.Belt is { } belt && belt.ActiveToolId == e.ToolId
                ? belt.Range
                : Kit.Settings.Combat.TracerLength;
            var reach = Scene.Geometry.RayDistance(e.Origin, e.Direction, range);
            var end = e.Origin + e.Direction * reach;
            result = reach >= range - EndRange ? Miss : IsRock(end) ? Rock : Metal;
            return end.ToWorld(WallHeight);
        }

        private bool IsRock(Vector2 place)
        {
            MapSolid nearest = null;
            var best = float.PositiveInfinity;
            foreach (var solid in Scene.Geometry.Solids)
            {
                var distance = (solid.Center - place).magnitude - (solid.IsCircle ? solid.Radius : solid.Size.magnitude / 2f);
                if (distance < best)
                {
                    best = distance;
                    nearest = solid;
                }
            }

            return nearest != null && (nearest.Kind == AsteroidKind || nearest.Kind == ShatterlineKind);
        }

        private void HandleHit(CreatureHitEvent e)
        {
            if (Scene == null)
            {
                return;
            }

            var effects = Kit.Settings.Effects;
            var place = e.Position.ToWorld(Kit.Settings.Motion.CreatureHeight);
            if (e.Amount > 0f && !e.CreatureId.StartsWith(GameIds.Boss, StringComparison.Ordinal))
            {
                Kit.Effects.TryPlay(effects.Hit, place, Vector2.zero, effects.Seconds);
            }
            Kit.Vfx.Emit(VfxEvents.CreatureStruck, null, null, place);
        }

        private void HandleResisted(CreatureResistedEvent e)
        {
            if (Scene != null && !e.CreatureId.StartsWith(GameIds.Boss, StringComparison.Ordinal))
            {
                Kit.Vfx.Emit(VfxEvents.Immune, null, null, Kit.Muzzle, e.Position.ToWorld(BodyHeight(0f)), VfxArgs.Default);
            }
        }

        private void HandleCaptured(CreatureCapturedEvent e)
        {
            if (Scene == null)
            {
                return;
            }

            var effects = Kit.Settings.Effects;
            var place = e.Position.ToWorld(BodyHeight(0f));
            if (Kit.Effects.TryPlay(effects.CreatureCaptured, place, Vector2.zero, effects.Seconds))
            {
                return;
            }

            if (!IsLocal(e.Player))
            {
                Kit.Vfx.Emit(VfxEvents.HandCaptured, null, null,
                    Kit.Game.Flyers.TryGet(e.Player, out var flyer) ? flyer.Position.ToWorld(Kit.Settings.Combat.HandHeight) : place,
                    place, VfxArgs.Default);
                return;
            }

            var args = VfxArgs.Default;
            args.FollowsMuzzle = true;
            var isBeam = _heldId == e.CreatureId;
            Kit.Vfx.Emit(isBeam ? VfxEvents.BeamCaptured : VfxEvents.HandCaptured, isBeam ? GameIds.PlasmaTether : null, null,
                Kit.Muzzle, isBeam ? _heldPlace : place, args);
            _heldId = null;
        }

        private void HandleEscaped(CreatureEscapedEvent e)
        {
            if (Scene != null && IsLocal(e.Player))
            {
                var args = VfxArgs.Default;
                args.FollowsMuzzle = true;
                Kit.Vfx.Emit(VfxEvents.BeamEscaped, GameIds.PlasmaTether, null, Kit.Muzzle,
                    _heldId == e.CreatureId ? _heldPlace : e.Position.ToWorld(BodyHeight(0f)), args);
                _heldId = null;
            }
        }

        private void HandleNotice(NoticePostedEvent e)
        {
            var belt = Kit.Game.Gear.Belt;
            if (Scene != null && belt != null && e.Text.Key == EmptyNotice)
            {
                Kit.Vfx.Emit(VfxEvents.Empty, belt.ActiveToolId, null,
                    Kit.Muzzle, Kit.Muzzle + belt.Aim.ToWorld(), VfxArgs.Default);
            }
        }

        private sealed class Frozen
        {
            public float Seconds;
            public float Remaining;
            public float Age;
            public Vector3 Place;
        }
    }
}
