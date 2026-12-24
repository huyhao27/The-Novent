using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>What one animal knows about players: whom it minds, what it sees, how long it lost them.</summary>
    public sealed class CreatureAwareness
    {
        private readonly CreatureSpecies _species;
        private readonly CreatureBody _body;
        private float _retargetSeconds;
        private float _grudgeSeconds;
        private IFlyer _culprit;
        private float _seenSeconds;

        public CreatureAwareness(CreatureSpecies species, CreatureBody body)
        {
            _species = species;
            _body = body;
        }

        /// <summary>The flyer it reacts to; null when nobody valid is out there.</summary>
        public IFlyer Target { get; private set; }

        /// <summary>Seconds the target has been out of its range.</summary>
        public float FarSeconds { get; set; }

        /// <summary>Seconds the target has been behind something.</summary>
        public float UnseenSeconds { get; set; }

        /// <summary>Nearest flyer, checked every RetargetInterval; whoever hurt a retaliating species comes first while it remembers.</summary>
        public void UpdateTarget(FlyerTargets targets, float deltaTime)
        {
            _grudgeSeconds = StepTimer.CountDown(_grudgeSeconds, deltaTime);
            _retargetSeconds = StepTimer.CountDown(_retargetSeconds, deltaTime);
            if (_grudgeSeconds > 0f && targets.IsValid(_culprit))
            {
                Target = _culprit;
                return;
            }
            _culprit = null;
            if (_retargetSeconds <= 0f || !targets.IsValid(Target))
            {
                Target = targets.Nearest(_body.Position);
                _retargetSeconds = _species.RetargetSeconds;
            }
        }

        public void Blame(IFlyer culprit)
        {
            if (culprit != null && _species.IsRetaliating)
            {
                _culprit = culprit;
                _grudgeSeconds = _species.Definition.Ai.MemorySeconds;
            }
        }

        /// <summary>True once its target stayed in sight for the species' confirm time.</summary>
        public bool Notices(IMapGeometry geometry, float deltaTime)
        {
            var isSeeing = Sees(geometry);
            _seenSeconds = isSeeing ? _seenSeconds + deltaTime : 0f;
            return isSeeing && StepTimer.HasReached(_seenSeconds, _species.Definition.Ai.ConfirmSeconds);
        }

        /// <summary>The target went farther than the species follows, from its anchor or from itself.</summary>
        public bool IsTargetBeyondReach(Vector2 anchor)
        {
            var ai = _species.Definition.Ai;
            var from = ai.IsDisengageFromAnchor ? anchor : _body.Position;
            return Vector2.Distance(from, Target.Position) > ai.DisengageDistance;
        }

        public void ForgetLoss()
        {
            FarSeconds = 0f;
            UnseenSeconds = 0f;
        }

        private bool Sees(IMapGeometry geometry)
        {
            if (Target == null)
            {
                return false;
            }
            var stats = _species.Definition.Stats;
            var offset = Target.Position - _body.Position;
            return offset.sqrMagnitude <= stats.DetectionRadius * stats.DetectionRadius
                && Mathf.Abs(CreatureBody.DeltaAngle(_body.FacingDegrees, CreatureBody.AngleOf(offset))) <= stats.DetectionAngle / 2f
                && geometry.HasLineOfSight(_body.Position, Target.Position);
        }
    }
}
