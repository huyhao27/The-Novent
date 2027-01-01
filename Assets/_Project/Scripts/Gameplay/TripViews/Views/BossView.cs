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

        private readonly List<(MapMark Mark, string CreatureId, BodyShader Shader)> _anchors = new();
        private readonly MarkerSet _anchorPictures;
        private readonly AttackPainter _attacks;
        private readonly BodyShader _bodyShader = new();
        private ISpriteView _body;
        private readonly Dictionary<string, BossHitFlash> _flashes = new();
        private bool _isRight;
        private bool _hasPaintedChains;
        private int _phase;
        private float _sinceLoose = float.PositiveInfinity;
        public BossView(TripViewKit kit)
            : base(kit)
        {
            _anchorPictures = new MarkerSet(kit);
            _attacks = new AttackPainter(kit);
            EventBus<CreatureHitEvent>.Subscribe(HandleHit);
        }

        public override void Refresh(in TripFrame frame)
        {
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
                _bodyShader.Apply(_body, Vector3.zero, 0f, 0f);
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
                    _anchors.Add((mark, $"{GameIds.Boss}:{mark.Id}", new BodyShader()));
                }
            }
            _anchorPictures.Resize(_anchors.Count);
            _hasPaintedChains = Kit.HasArt(GameIds.Boss, ChainedState);
        }

        protected override void OnLeave()
        {
            _phase = 0;
            _sinceLoose = float.PositiveInfinity;
            _flashes.Clear();
            for (var i = 0; i < _anchors.Count; i++)
            {
                var sprite = _anchorPictures.ViewAt(i);
                if (sprite != null)
                {
                    _anchors[i].Shader.Apply(sprite, Vector3.zero, 0f, 0f);
                }
            }
            _anchors.Clear();
            _anchorPictures.Clear();
            if (_body != null)
            {
                _bodyShader.Apply(_body, Vector3.zero, 0f, 0f);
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
            _bodyShader.Apply(_body, Vector3.zero, WhiteAt(body.Id, frame.Time), 0f);

            if (body.Attack is { } attack)
            {
                _attacks.Draw(attack, frame.Time);
            }
            if (boss.IsCoreOpen)
            {
                var core = Kit.Settings.Colors.Valid;
                Kit.Shapes.AddTopRing(position, body.HitRadius, Kit.Settings.Combat.TargetRingWidth, core);
                core.a = CoreGlowAlpha * Pulse(Kit.IsSteady ? 0f : frame.Time);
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

        private void DrawRoomCore(IBoss boss, in TripFrame frame)
        {
            if (boss.IsRoomCoreReady)
            {
                var ring = Kit.Settings.Colors.Slipping;
                ring.a = RoomCoreAlpha * Pulse(Kit.IsSteady ? 0f : frame.Time);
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
                var (mark, creatureId, shader) = _anchors[i];
                var stands = Kit.Game.Creatures.TryGet(creatureId, out var anchor);
                var state = stands ? BossLook.AnchorState(anchor.Hp, anchor.MaxHp) : VisualStates.Broken;
                var marker = Marker.Of(creatureId, state, mark.Position);
                var white = WhiteAt(creatureId, frame.Time);
                if (!frame.Window.Contains(marker.Position, marker.Height, 0f) && _anchorPictures.ViewAt(i) is { } previous)
                {
                    shader.Apply(previous, Vector3.zero, 0f, 0f);
                }

                if (_anchorPictures.Draw(i, marker, frame.Window))
                {
                    shader.Apply(_anchorPictures.ViewAt(i), Vector3.zero, white, 0f);
                }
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

        private float WhiteAt(string partId, float time)
        {
            return _flashes.TryGetValue(partId, out var flash) ? flash.WhiteAt(time, Kit.IsSteady) : 0f;
        }

        private void HandleHit(CreatureHitEvent e)
        {
            if (Scene == null || e.Amount <= 0f ||
                (e.CreatureId != GameIds.Boss && !e.CreatureId.StartsWith(GameIds.Boss + ":", System.StringComparison.Ordinal)))
            {
                return;
            }

            _flashes.TryGetValue(e.CreatureId, out var flash);
            flash.Hit(Time.time);
            _flashes[e.CreatureId] = flash;
        }
    }
}
