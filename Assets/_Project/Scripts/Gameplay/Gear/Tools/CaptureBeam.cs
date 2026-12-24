using Novent.Core.Events;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>
    /// Holding a creature until it is taken. Progress runs while the aim is good; otherwise the grace
    /// period does, and used grace only comes back after a steady moment (combat-driftlife.md 2.4).
    /// </summary>
    public sealed class CaptureBeam
    {
        // Steps are added up in floats; without this a 1.2 s hold could take one step more than 60.
        private const double Tolerance = 1e-5;
        private const float RangeTolerance = 1e-4f;
        private const float RightAngle = 90f;

        private readonly ToolContext _context;
        private CaptureDef _capture;
        private double _progress;
        private double _graceLeft;
        private double _steadySeconds;

        public CaptureBeam(ToolContext context)
        {
            _context = context;
        }

        /// <summary>Null when nothing is held.</summary>
        public string TargetId { get; private set; }

        public bool IsActive => TargetId != null;

        public bool IsSlipping { get; private set; }

        public float Progress => IsActive ? Mathf.Clamp01((float)_progress) : 0f;

        public float Grace
        {
            get
            {
                if (!IsActive)
                {
                    return 0f;
                }
                return _capture.GraceSeconds > 0f ? Mathf.Clamp01((float)(_graceLeft / _capture.GraceSeconds)) : 1f;
            }
        }

        public void Begin(ICreature creature, CaptureDef capture)
        {
            TargetId = creature.Id;
            _capture = capture;
            _progress = 0.0;
            _graceLeft = capture.GraceSeconds;
            _steadySeconds = 0.0;
            IsSlipping = false;
            _context.Requests.Send(new HoldCreatureRequest { CreatureId = TargetId, IsHeld = true });
        }

        public void Step(in ToolStep step, float secondsMultiplier)
        {
            if (!IsActive)
            {
                return;
            }
            if (!_context.Creatures.TryGet(TargetId, out var creature) || creature.Hp <= 0f)
            {
                // Dead or taken by someone else: it did not escape.
                End();
                return;
            }

            IsSlipping = step.IsStunned || !step.IsSelected || !step.Command.FireHeld || !IsOnTarget(creature);
            if (IsSlipping)
            {
                _steadySeconds = 0.0;
                _graceLeft -= step.DeltaTime;
                if (_graceLeft <= Tolerance)
                {
                    Escape();
                }
                return;
            }

            _progress += step.DeltaTime / (_capture.Seconds * secondsMultiplier);
            _steadySeconds += step.DeltaTime;
            if (_steadySeconds >= _capture.GraceRecoverySeconds - Tolerance)
            {
                _graceLeft = _capture.GraceSeconds;
            }
            if (_progress >= 1.0 - Tolerance)
            {
                var captured = TargetId;
                TargetId = null;
                _context.Requests.Send(new CaptureCreatureRequest { CreatureId = captured });
            }
        }

        /// <summary>The creature gets away with the HP it has now.</summary>
        public void Escape()
        {
            if (IsActive && _context.Creatures.TryGet(TargetId, out var creature) && creature.Hp > 0f)
            {
                EventBus<CreatureEscapedEvent>.Publish(
                    new CreatureEscapedEvent(_context.Owner, creature.Id, creature.SpeciesId, creature.Position));
            }
            End();
        }

        /// <summary>Lets go without calling it an escape.</summary>
        public void End()
        {
            if (!IsActive)
            {
                return;
            }
            var released = TargetId;
            TargetId = null;
            IsSlipping = false;
            if (_context.Creatures.TryGet(released, out _))
            {
                _context.Requests.Send(new HoldCreatureRequest { CreatureId = released, IsHeld = false });
            }
        }

        private bool IsOnTarget(ICreature creature)
        {
            var toCreature = creature.Position - _context.Origin;
            var distance = toCreature.magnitude;
            if (distance > _capture.Range + RangeTolerance)
            {
                return false;
            }
            if (distance <= creature.HitRadius)
            {
                return true;
            }
            // Up close the body covers a wider angle than the tolerance: the beam still touches it.
            var bodyAngle = Mathf.Min(RightAngle, Mathf.Asin(creature.HitRadius / distance) * Mathf.Rad2Deg);
            var direction = toCreature / distance;
            var offAngle = Mathf.Acos(Mathf.Clamp(Vector2.Dot(_context.Aim, direction), -1f, 1f)) * Mathf.Rad2Deg;
            return offAngle <= Mathf.Max(_capture.AngleTolerance, bodyAngle) + RangeTolerance
                && _context.IsClear(direction, distance - creature.HitRadius);
        }
    }
}
