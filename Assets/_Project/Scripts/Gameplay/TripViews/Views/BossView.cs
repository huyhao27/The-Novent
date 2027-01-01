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
        // Phase 1 is the web model; the painted sprite stays for the other phases and as the way back.
        private ScrapmawBody _model;
        private BossMotion _motion;
        private bool _hasPaintedChains;
        private int _phase;
        private float _sinceLoose = float.PositiveInfinity;
        public BossView(TripViewKit kit)
            : base(kit)
        {
            _anchorPictures = new MarkerSet(kit);
            _attacks = new AttackPainter(kit);
            _model = ScrapmawBody.Load();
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
                if (_model != null && boss.Phase <= 1)
                {
                    DrawModel(boss, body, position, frame);
                }
                else
                {
                    DrawBody(boss, body, position, frame);
                }
                DrawRoomCore(boss, frame);
            }
            else if (Kit.Game.Film?.BossFall is { } fall)
            {
                _body ??= Kit.Sprites.Rent();
                var pose = fall.HasLanded ? VisualStates.OfMood(CreatureMood.Dead)
                    : BossLook.BodyState(2, CreatureMood.Chasing, false, false, _isRight);
                _body.Show(GameIds.Boss, pose);
                _body.SetPosition(fall.Position);
                _body.SetTilt(fall.HasLanded ? 0f : fall.Tilt);
                _body.SetFlip(fall.HasLanded && fall.IsMirrored);
                _bodyShader.Apply(_body, Vector3.zero, 0f, 0f);
            }
            else
            {
                ReturnSprite();
            }
            DrawAnchors(isAlive, position, frame);
        }

        public override void Dispose()
        {
            EventBus<CreatureHitEvent>.Unsubscribe(HandleHit);
            _model?.Dispose();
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
            _motion = null;
            ReturnSprite();
        }

        private void ReturnSprite()
        {
            if (_body == null)
            {
                return;
            }
            _bodyShader.Apply(_body, Vector3.zero, 0f, 0f);
            _body.SetTilt(0f);
            _body.SetFlip(false);
            Kit.Sprites.Return(_body);
            _body = null;
        }

        private void DrawModel(IBoss boss, ICreature body, Vector2 position, in TripFrame frame)
        {
            ReturnSprite();
            _phase = boss.Phase;
            _motion ??= new BossMotion();
            var flyer = Kit.Game.Flyers.Local;
            var target = flyer != null ? flyer.Position : position + body.Facing;
            var input = new BossMotionInput
            {
                X = position.x,
                Z = position.y,
                PlayerX = target.x,
                PlayerZ = target.y,
                Time = frame.Time,
                Dt = frame.DeltaTime,
                BrokenN = true,
                BrokenS = true,
                BrokenE = true,
                Attack = -1,
                IsReduced = Kit.Comfort.IsMotionReduced
            };
            for (var i = 0; i < _model.White.Length; i++)
            {
                _model.White[i] = 0f;
            }
            var own = WhiteAt(body.Id, frame.Time);
            _model.White[0] = _model.White[1] = _model.White[2] = _model.White[3] = _model.White[7] = own;
            foreach (var (mark, creatureId, _) in _anchors)
            {
                // The arm that reaches this mark: 0 north, 1 south, 2 east of the pillar.
                var from = mark.Position - position;
                var arm = Mathf.Abs(from.x) > Mathf.Abs(from.y) ? 2 : from.y > 0f ? 0 : 1;
                _model.White[4 + arm] = WhiteAt(creatureId, frame.Time);
                if (!Kit.Game.Creatures.TryGet(creatureId, out var anchor) || anchor.Hp <= 0f)
                {
                    continue;
                }
                switch (arm)
                {
                    case 0: input.BrokenN = false; input.HpN = anchor.Hp; break;
                    case 1: input.BrokenS = false; input.HpS = anchor.Hp; break;
                    default: input.BrokenE = false; input.HpE = anchor.Hp; break;
                }
            }
            if (body.Attack is { } attack)
            {
                input.Attack = attack.Id switch
                {
                    "scrapmaw_stab" => 0,
                    "scrapmaw_whip" => 1,
                    _ => attack.Type == "Cone" ? 2 : 0
                };
                input.IsWarning = !attack.IsActive;
                input.T = attack.Elapsed;
                input.Telegraph = attack.Duration;
                input.Dir = Mathf.Atan2(attack.Direction.y, attack.Direction.x);
                input.Wall = ToWall(position, attack.Direction, attack.Length);
                _attacks.Draw(attack, frame.Time);
            }
            _model.Draw(_motion.Step(input), position);
        }

        // The zone the pillar stands in, as the web clips a strike; the whole map when none holds it.
        private Rect Room(Vector2 at)
        {
            foreach (var zone in Scene.Zones)
            {
                var min = zone.Outline[0];
                var max = min;
                for (var i = 1; i < zone.Outline.Count; i++)
                {
                    min = Vector2.Min(min, zone.Outline[i]);
                    max = Vector2.Max(max, zone.Outline[i]);
                }
                if (at.x >= min.x && at.x <= max.x && at.y >= min.y && at.y <= max.y)
                {
                    return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                }
            }
            return Scene.Geometry.Bounds;
        }

        // How far the limb can reach before it meets the edge of the room.
        private float ToWall(Vector2 from, Vector2 direction, float length)
        {
            var room = Room(from);
            if (direction.x != 0f)
            {
                length = Mathf.Min(length, ((direction.x > 0f ? room.xMax : room.xMin) - from.x) / direction.x);
            }
            if (direction.y != 0f)
            {
                length = Mathf.Min(length, ((direction.y > 0f ? room.yMax : room.yMin) - from.y) / direction.y);
            }
            return Mathf.Max(0f, length);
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
