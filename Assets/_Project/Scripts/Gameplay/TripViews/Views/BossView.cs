using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Scrapmaw: body, the anchors and chains holding it, its open core and the core of the room.</summary>
    public sealed class BossView : TripView
    {
        private const string AnchorKind = "BossAnchor";
        // Its picture shows the chains as well.
        private const string ChainedState = "Phase1";
        private const float ChainHeight = 0.6f;
        private const float ChainWidth = 0.09f;
        private const float InkWidth = 0.17f;
        private const float RoomCoreRingWidth = 0.05f;
        private const float RoomCoreAlpha = 0.8f;
        private const float RoomCoreGlow = 1.6f;
        private const float CoreGlowAlpha = 0.6f;
        private const float PulseSpeed = 5f;

        private readonly List<(MapMark Mark, string CreatureId)> _anchors = new();
        private readonly MarkerSet _anchorPictures;
        private readonly AttackPainter _attacks;
        private readonly BodyShader _bodyShader = new();
        private ISpriteView _body;
        private string _hitPart;
        private float _flashLeft;
        private bool _isRight;
        private bool _hasPaintedChains;
        private int _phase;
        private float _sinceLoose = float.PositiveInfinity;
        private float _sinceHit = float.PositiveInfinity;
        private Vector2 _hitSpot;

        public BossView(TripViewKit kit)
            : base(kit)
        {
            _anchorPictures = new MarkerSet(kit);
            _attacks = new AttackPainter(kit);
            EventBus<CreatureHitEvent>.Subscribe(HandleHit);
        }

        public override void Refresh(in TripFrame frame)
        {
            _flashLeft -= frame.DeltaTime;
            _sinceHit += frame.DeltaTime;
            _sinceLoose += frame.DeltaTime;
            var boss = Kit.Game.Creatures.Boss;
            var position = Vector2.zero;
            var isAlive = Kit.Game.Creatures.TryGet(GameIds.Boss, out var body) && boss != null;
            if (isAlive)
            {
                position = Vector2.LerpUnclamped(body.PreviousPosition, body.Position, frame.Alpha);
                DrawBody(boss, body, position, frame);
                DrawRoomCore(boss, frame);
            }
            else if (_body != null)
            {
                Kit.Sprites.Return(_body);
                _body = null;
            }
            DrawAnchors(isAlive, position, frame);
        }

        public override void Dispose()
        {
            EventBus<CreatureHitEvent>.Unsubscribe(HandleHit);
        }

        protected override void OnEnter()
        {
            foreach (var mark in Scene.Marks)
            {
                if (mark.Kind == AnchorKind)
                {
                    _anchors.Add((mark, $"{GameIds.Boss}:{mark.Id}"));
                }
            }
            _anchorPictures.Resize(_anchors.Count);
            _hasPaintedChains = Kit.HasArt(GameIds.Boss, ChainedState);
        }

        protected override void OnLeave()
        {
            _phase = 0;
            _sinceLoose = float.PositiveInfinity;
            _anchors.Clear();
            _anchorPictures.Clear();
            if (_body != null)
            {
                Kit.Sprites.Return(_body);
                _body = null;
            }
        }

        private void DrawBody(IBoss boss, ICreature body, Vector2 position, in TripFrame frame)
        {
            _isRight = CreatureLook.FacesRight(body.Facing, _isRight, Kit.Settings.Motion.FlipDeadZone);
            _body ??= Kit.Sprites.Rent();
            _body.Show(GameIds.Boss, BossLook.BodyState(boss.Phase, body.Mood, boss.IsCoreOpen, boss.IsStunned, _isRight));
            _body.SetPosition(position);
            Move(boss.Phase, frame.Time);
            LightHitSpot();

            if (body.Attack is { } attack)
            {
                _attacks.Draw(attack, frame.Time);
            }
            if (boss.IsCoreOpen)
            {
                var core = Kit.Settings.Colors.Valid;
                Kit.Shapes.AddTopRing(position, body.HitRadius, Kit.Settings.Combat.TargetRingWidth, core);
                core.a = CoreGlowAlpha * Pulse(Kit.Comfort.IsFlickerReduced ? 0f : frame.Time);
                Kit.Shapes.AddGlow(position.ToWorld(ChainHeight), body.HitRadius * 2f, core);
            }
        }

        private void Move(int phase, float time)
        {
            if (_phase == 1 && phase > 1)
            {
                _sinceLoose = 0f;
            }

            _phase = phase;
            var posture = Posture.Rest;
            if (!Kit.Comfort.IsMotionReduced)
            {
                posture.Stretch = CreatureFlourish.BossStretch(time, _sinceLoose, Kit.Settings.Flourish);
            }

            posture.ApplyStretch(_body, 1f);
        }

        // Too large to flash as a whole: only the spot that was hit lights up.
        private void LightHitSpot()
        {
            var settings = Kit.Settings.Flourish;
            if (_sinceHit < settings.HitLightSeconds)
            {
                Kit.Shapes.AddSoftEllipse(IsoView.PushBack(_hitSpot.ToWorld(settings.HitLightHeight), ShapeBatch.OnTop),
                    Vector2.one * settings.HitLightRadius, 0f,
                    new Color(1f, 1f, 1f, settings.HitLightAlpha * (1f - _sinceHit / settings.HitLightSeconds)));
            }

            _bodyShader.Apply(_body, Vector3.zero, 0f, settings.HitRim * Mathf.Clamp01(1f - _sinceHit / settings.HitLightSeconds));
        }

        private void DrawRoomCore(IBoss boss, in TripFrame frame)
        {
            if (boss.IsRoomCoreReady)
            {
                var ring = Kit.Settings.Colors.Slipping;
                ring.a = RoomCoreAlpha * Pulse(Kit.Comfort.IsFlickerReduced ? 0f : frame.Time);
                Kit.Shapes.AddTopRing(boss.RoomCorePosition, boss.RoomCoreRange, RoomCoreRingWidth, ring);
                Kit.Shapes.AddGlow(boss.RoomCorePosition.ToWorld(ChainHeight), RoomCoreGlow, ring);
            }
            if (boss.RoomCoreAttack is { } blast)
            {
                _attacks.Draw(blast, frame.Time);
            }
        }

        private void DrawAnchors(bool isBossAlive, Vector2 body, in TripFrame frame)
        {
            for (var i = 0; i < _anchors.Count; i++)
            {
                var (mark, creatureId) = _anchors[i];
                var stands = Kit.Game.Creatures.TryGet(creatureId, out var anchor);
                var state = stands ? BossLook.AnchorState(anchor.Hp, anchor.MaxHp) : VisualStates.Broken;
                var marker = Marker.Of(creatureId, state, mark.Position);
                marker.Tint = TintOf(creatureId);
                _anchorPictures.Draw(i, marker, frame.Window);
                if (!stands)
                {
                    continue;
                }
                if (isBossAlive && _phase <= 1 && !_hasPaintedChains)
                {
                    var from = mark.Position.ToWorld(ChainHeight);
                    var to = body.ToWorld(ChainHeight);
                    Kit.Shapes.AddLine(from, to, InkWidth, Kit.Settings.Colors.Ink);
                    Kit.Shapes.AddLine(from, to, ChainWidth, Kit.Settings.Colors.Locked);
                }
                if (anchor.Attack is { } attack)
                {
                    _attacks.Draw(attack, frame.Time);
                }
            }
        }

        private static float Pulse(float time)
        {
            return 0.75f + 0.25f * Mathf.Sin(time * PulseSpeed);
        }

        private Color TintOf(string partId)
        {
            return _flashLeft > 0f && _hitPart == partId ? Kit.Settings.Motion.HitFlash : Color.white;
        }

        private void HandleHit(CreatureHitEvent e)
        {
            if (e.CreatureId == GameIds.Boss)
            {
                _sinceHit = 0f;
                _hitSpot = e.Position;
                return;
            }

            _hitPart = e.CreatureId;
            _flashLeft = Kit.Settings.Motion.HitFlashSeconds;
        }
    }
}
