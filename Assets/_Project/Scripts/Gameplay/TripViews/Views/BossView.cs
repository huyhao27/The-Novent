using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Scrapmaw: body, the anchors and chains holding it, its open core and the core of the room.</summary>
    public sealed class BossView : TripView
    {
        private const string AnchorKind = "BossAnchor";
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
        private ISpriteView _body;
        private string _hitPart;
        private float _flashLeft;
        private bool _isRight;
        private int _phase;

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
            _phase = 0;
            foreach (var mark in Scene.Marks)
            {
                if (mark.Kind == AnchorKind)
                {
                    _anchors.Add((mark, $"{GameIds.Boss}:{mark.Id}"));
                }
            }
            _anchorPictures.Resize(_anchors.Count);
        }

        protected override void OnLeave()
        {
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
            _body.SetTint(TintOf(GameIds.Boss));

            if (body.Attack is { } attack)
            {
                _attacks.Draw(attack, frame.Time);
            }
            if (boss.IsCoreOpen)
            {
                var core = Kit.Settings.Colors.Valid;
                Kit.Shapes.AddTopRing(position, body.HitRadius, Kit.Settings.Combat.TargetRingWidth, core);
                core.a = CoreGlowAlpha * Pulse(frame.Time);
                Kit.Shapes.AddGlow(position.ToWorld(ChainHeight), body.HitRadius * 2f, core);
            }
            if (_phase != 0 && _phase != boss.Phase)
            {
                Kit.Game.Camera.Shake(Kit.Settings.Combat.BossPhaseShake, Kit.Settings.Combat.BossPhaseShakeSeconds);
            }
            _phase = boss.Phase;
        }

        private void DrawRoomCore(IBoss boss, in TripFrame frame)
        {
            if (boss.IsRoomCoreReady)
            {
                var ring = Kit.Settings.Colors.Slipping;
                ring.a = RoomCoreAlpha * Pulse(frame.Time);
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
                if (isBossAlive)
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
            _hitPart = e.CreatureId;
            _flashLeft = Kit.Settings.Motion.HitFlashSeconds;
        }
    }
}
