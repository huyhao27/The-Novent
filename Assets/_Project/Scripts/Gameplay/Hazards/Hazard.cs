using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Hazards
{
    /// <summary>
    /// One hazard on the map. Its state comes from the timeline, with hit limits per exposed flyer.
    /// </summary>
    public sealed class Hazard : IHazard
    {
        private const float Tiny = 1e-6f;

        private readonly HazardProfile _profile;
        private readonly float _phaseOffset;
        private readonly float _length;
        private readonly Vector2 _direction;

        private int _cycle = -1;
        private readonly Dictionary<PlayerId, (int Cycle, int Hits, long NextHit)> _hitLimits = new();

        public Hazard(HazardSite site, HazardProfile profile)
        {
            _profile = profile ?? throw new ArgumentNullException(nameof(profile));
            Id = site.Id;
            Start = site.Start;
            End = site.End;
            _phaseOffset = site.PhaseOffset;
            var path = End - Start;
            _length = path.magnitude;
            _direction = _length > Tiny ? path / _length : Vector2.right;
        }

        public string Id { get; }

        public string ProfileId => _profile.Id;

        public HazardPhase Phase { get; private set; }

        public bool IsPowered { get; private set; } = true;

        public float PhaseProgress { get; private set; }

        public Vector2 Start { get; }

        public Vector2 End { get; }

        public Vector2 Position { get; private set; }

        public Vector2 PreviousPosition { get; private set; }

        public float HalfWidth => _profile.HalfWidth;

        public Vector2 DriftVelocity => _profile.IsDrifting ? _direction * _profile.MoveSpeed : Vector2.zero;

        public float WarningSeconds => _profile.WarningSeconds;

        /// <summary>Velocity of the jet while it blows; zero for anything that is not a vent.</summary>
        public Vector2 Flow => _profile.IsFlow && Phase == HazardPhase.Active ? _direction * _profile.PushSpeed : Vector2.zero;

        public float DistanceTo(Vector2 point)
        {
            var local = point - (Start + End) * 0.5f;
            var along = Mathf.Abs(Vector2.Dot(local, _direction)) - _length * 0.5f;
            var across = Mathf.Abs(_direction.x * local.y - _direction.y * local.x) - HalfWidth;
            var outside = new Vector2(Mathf.Max(along, 0f), Mathf.Max(across, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(along, across), 0f);
        }

        public void MoveTo(long step, double stepSeconds, bool isOff = false)
        {
            var moment = HazardTimeline.At(_profile, _length, _phaseOffset, step, stepSeconds);
            IsPowered = !isOff;
            Phase = isOff ? HazardPhase.Resting : moment.Phase;
            PhaseProgress = isOff ? 0f : moment.PhaseProgress;
            var position = Start + _direction * moment.Travelled;
            var isNewPass = moment.Cycle != _cycle;
            // Back at Start: a view blending from the old end would streak across the map.
            PreviousPosition = isNewPass ? position : Position;
            Position = position;
            if (isNewPass)
            {
                _cycle = moment.Cycle;
            }
        }

        /// <summary>Hits the player when touching and allowed to by the profile's limits.</summary>
        public void TryHit(IFlyer flyer, long step, double stepSeconds)
        {
            if (_profile.IsFlow || Phase != HazardPhase.Active || flyer.IsInvulnerable || !IsTouching(flyer))
            {
                return;
            }
            var hasHit = _hitLimits.TryGetValue(flyer.Owner, out var limit);
            var hits = hasHit && limit.Cycle == _cycle ? limit.Hits : 0;
            var isSpent = _profile.MaxHitsPerActivation > 0
                ? hits >= _profile.MaxHitsPerActivation
                : hasHit && step < limit.NextHit;
            if (isSpent || !flyer.TakeHit(HitOn(flyer)))
            {
                return;
            }
            _hitLimits[flyer.Owner] = (_cycle, hits + 1, step + HazardTimeline.Steps(_profile.HitIntervalSeconds, stepSeconds));
        }

        private bool IsTouching(IFlyer flyer)
        {
            var gap = _profile.IsDrifting
                ? Vector2.Distance(flyer.Position, Position) - HalfWidth
                : DistanceTo(flyer.Position);
            return gap < flyer.Radius;
        }

        private FlyerHit HitOn(IFlyer flyer)
        {
            // Debris throws the player away from its centre, or ahead of it on a dead-centre hit.
            var away = flyer.Position - Position;
            var direction = _profile.IsDrifting && away.magnitude > Tiny ? away.normalized : _direction;
            return new FlyerHit
            {
                SourceId = Id,
                IsHazard = true,
                OxygenDamage = _profile.OxygenDamage,
                PushVelocity = direction * _profile.PushSpeed,
                PushSeconds = _profile.PushSeconds,
                StunSeconds = _profile.StunSeconds,
                InterruptsInteraction = true
            };
        }
    }
}
