using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Scrapmaw in its room (combat-driftlife 2.11, 2.12). Holds what every stage of the fight shares and
    /// runs the current one; each stage is a BossState.
    /// </summary>
    public sealed class BossFight : IBoss
    {
        private readonly string _sceneId;
        private readonly CreatureContext _context;
        private readonly Func<int, float> _hpScale;
        private readonly Action _partsChanged;
        private BossState _state;
        private float _emptySeconds;
        private float _coreOpenSeconds;
        private float _anchorRest;
        private float _turnIn;
        private float _extraTelegraph;
        private AttackDef[] _follow = Array.Empty<AttackDef>();
        private int _followIndex;
        private int _doorReaims;
        private int _coreCracks;
        private bool _needsClosing;
        private readonly BossCharge _charge;
        private readonly Func<int> _losses;

        /// <param name="hpScale">HP factor for a crew size.</param>
        /// <param name="partsChanged">The list of targets is different now.</param>
        public BossFight(
            BossDef definition,
            BossArena arena,
            string sceneId,
            CreatureContext context,
            Func<int, float> hpScale,
            Action partsChanged,
            Func<int> losses)
        {
            Definition = definition;
            Arena = arena;
            _losses = losses;
            _charge = new BossCharge(this);
            _sceneId = sceneId;
            _context = context;
            _hpScale = hpScale;
            _partsChanged = partsChanged;
            Rebuild();
        }

        public BossDef Definition { get; }

        public BossArena Arena { get; }


        public IMapGeometry Geometry => _context.Geometry;

        public BossPart Body { get; private set; }

        public IReadOnlyList<BossPart> Anchors { get; private set; }

        public RoomDischarge Discharge { get; private set; }

        /// <summary>Never null while a state steps.</summary>
        public IFlyer Target { get; private set; }

        public float TargetDistance { get; private set; }

        public float BodyRadius => Body.Body.Radius;

        public float AnchorBreakRestRemaining => _anchorRest;

        public int CoreCracks => _coreCracks;

        public BossImpact? LastImpact { get; private set; }

        private BossDef.Turn CurrentTurn => Phase == 1
            ? Definition.AnchorTurns[Mathf.Clamp(AnchorsLeft - 1, 0, Definition.AnchorTurns.Length - 1)]
            : Body.Hp <= Body.MaxHp / 2f ? Definition.HalfCoreTurn : Definition.CoreTurn;

        public string Id => Definition.Id;

        public Vector2 Position => Body.Position;

        public bool IsFighting => _state.IsFighting;

        public bool IsDefeated => _state is DefeatedState;

        public int Phase => _state.Phase;

        public int AnchorsLeft
        {
            get
            {
                var left = 0;
                for (var i = 0; i < Anchors.Count; i++)
                {
                    left += Anchors[i].Hp > 0f ? 1 : 0;
                }
                return left;
            }
        }

        public bool IsCoreOpen => _state.CanCoreOpen && _coreOpenSeconds > 0f;

        public float CoreOpenRemaining => IsCoreOpen ? _coreOpenSeconds : 0f;

        public bool IsStunned => IsCoreOpen;

        public bool IsRebounding => _charge.IsRebounding;

        public Vector2 RoomCorePosition => Arena.Core;

        public float RoomCoreRange => Definition.Discharge.Radius;

public bool IsRoomCoreReady => _state.CanCoreOpen && !IsCoreOpen && Discharge.IsReady;

        public AttackView? RoomCoreAttack => Discharge.Run.ToView(Discharge.Body);

        /// <summary>Adds what can be shot now: the body, which stops shots even while they do nothing, and standing anchors.</summary>
        public void CollectTargets(List<ICreature> targets)
        {
            if (IsDefeated)
            {
                return;
            }
            targets.Add(Body);
            for (var i = 0; _state.HasAnchors && i < Anchors.Count; i++)
            {
                if (Anchors[i].Hp > 0f)
                {
                    targets.Add(Anchors[i]);
                }
            }
        }

        /// <summary>
        /// Returns false when the id is no current target of the boss. Dealt stays 0 when the hit has no
        /// effect: the closed body, or an anchor hit with anything but the Tether.
        /// </summary>
        public bool TryDamage(string partId, float amount, string toolId, out float dealt, out BossPart part)
        {
            dealt = 0f;
            part = FindTarget(partId);
            if (part == null)
            {
                return false;
            }
            Begin();
            if (part == Body)
            {
                if (IsCoreOpen)
                {
                    dealt = DamageCore(amount);
                }
            }
            else if (toolId == GameIds.PlasmaTether)
            {
                dealt = part.TakeDamage(amount);
                if (part.Hp <= 0f)
                {
                    LoseAnchor();
                }
            }
            return true;
        }

        /// <param name="isCrewHere">False while the crew is in another space; the fight then only counts down to its reset.</param>
        public void Step(float deltaTime, bool isCrewHere)
        {
            if (IsDefeated)
            {
                return;
            }
            Body.Body.BeginStep();
            var isSomeoneInside = isCrewHere && _context.Targets.IsAnyoneInside(Arena.Area);
            if (IsFighting)
            {
                _emptySeconds = isSomeoneInside ? 0f : _emptySeconds + deltaTime;
                if (StepTimer.HasReached(_emptySeconds, Definition.ResetSeconds))
                {
                    StartOver();
                    return;
                }
            }
            if (!isCrewHere || !TryPickTarget())
            {
                return;
            }
            if (!IsFighting)
            {
                if (!isSomeoneInside)
                {
                    return;
                }
                Begin();
            }

            TargetDistance = Vector2.Distance(Body.Position, Target.Position);
            _coreOpenSeconds = StepTimer.CountDown(_coreOpenSeconds, deltaTime);
            _state.Step(deltaTime);
            UpdateBodyTarget();
        }

        public void ChangeState(BossState next)
        {
            _state = next;
            next.Enter();
            _partsChanged();
        }

        internal void StartPhase()
        {
            _turnIn = Definition.FirstAttackDelay;
        }

        internal void StepTurn(float deltaTime)
        {
            _turnIn = StepTimer.CountDown(_turnIn, deltaTime);
            if (_anchorRest > 0f)
            {
                _anchorRest = StepTimer.CountDown(_anchorRest, deltaTime);
                return;
            }

            _charge.StepRebound(deltaTime);
            if (IsCoreOpen)
            {
                return;
            }
            if (Body.Run.IsRunning)
            {
                StepAttack(deltaTime);
                return;
            }
            if (_needsClosing)
            {
                _needsClosing = false;
                var closing = Pick(CurrentTurn.Close);
                if (closing != null)
                {
                    BeginAttack(closing);
                }
                return;
            }

            var turn = CurrentTurn;
            var opening = _turnIn <= 0f ? Pick(turn.Open) : null;
            if (opening != null)
            {
                _turnIn = turn.Interval;
                _follow = turn.Follow;
                _followIndex = 0;
                _doorReaims = 0;
                BeginAttack(opening);
            }
            else if (Phase == 2 && (TargetDistance > Definition.ChaseStopDistance
                || (_turnIn <= 0f && TargetDistance > BodyRadius + Target.Radius)))
            {
                Chase(deltaTime);
            }
            else
            {
                Body.Body.Stop();
            }
        }

        private void StepAttack(float deltaTime)
        {
            var run = Body.Run;
            var finished = run.Definition;
            if (run.Phase == AttackPhase.Active && finished.Type == AttackShapes.Dash)
            {
                run.Elapsed += deltaTime;
                _charge.Step(run, _context.Attacks, deltaTime);
                return;
            }
            if (run.Phase == AttackPhase.Telegraph && finished.Type == AttackShapes.Dash)
            {
                _charge.Backstep(run, deltaTime);
            }
            if (!_context.Attacks.Step(run, Body.Body, Geometry, Target, Body.Id, deltaTime))
            {
                run.End();
                ContinueTurn(finished);
            }
        }

        private void ContinueTurn(AttackDef finished)
        {
            while (_followIndex < _follow.Length)
            {
                var next = _follow[_followIndex];
                if (_charge.IsPillarBlocking(next))
                {
                    _followIndex++;
                    continue;
                }
                Vector2? aim = null;
                if (BossCharge.IsRam(next) && _charge.AimsThroughDoor(next, _charge.AimAtPlayer()))
                {
                    if (_doorReaims++ < Definition.DoorReaims)
                    {
                        BeginAttack(Definition.Brake);
                        return;
                    }
                    aim = _charge.AimAtDoorFrame();
                }
                _followIndex++;
                BeginAttack(next, aim);
                return;
            }
            _needsClosing = Phase == 2 && finished.Type == AttackShapes.Dash;
        }

        private AttackDef Pick(AttackDef[] attacks)
        {
            foreach (var attack in attacks)
            {
                if (TargetDistance >= attack.MinRange && TargetDistance <= attack.MaxRange && !_charge.IsPillarBlocking(attack))
                {
                    return attack;
                }
            }
            return null;
        }

        private void BeginAttack(AttackDef attack, Vector2? aim = null)
        {
            var body = Body.Body;
            var point = aim ?? (attack.Type == AttackShapes.Dash ? _charge.AimAtPlayer() : Target.Position);
            if (point != body.Position)
            {
                body.FacingDegrees = CreatureBody.AngleOf(point - body.Position);
            }
            body.Stop();
            Body.Run.Begin(attack, body.Facing, ignoresSight: true, extraTelegraph: _extraTelegraph,
                hasFixedAim: attack.IsTargetLockedAtStart);
        }

        private void Chase(float deltaTime)
        {
            var body = Body.Body;
            var pillar = Arena.CoreRadius > 0f ? Arena.CoreRadius + body.Radius + Definition.PillarClearance : 0f;
            var direction = PillarDetour.Direction(body.Position, Target.Position, Arena.Core, pillar);
            body.Slide(Geometry, direction * (Definition.Movement.ChaseSpeed * deltaTime), deltaTime);
            body.ClampInside(Arena.Area);
            body.FacingDegrees = CreatureBody.AngleOf(Target.Position - body.Position);
        }

        internal void StepDischarge(float deltaTime)
        {
            Discharge.Step(Body.Position, IsCoreOpen, CurrentTurn.DischargeInterval, _extraTelegraph,
                _context.Attacks, Geometry, Target, deltaTime);
        }

        internal void ExposeCore(BossImpact impact)
        {
            LastImpact = impact;
            Body.Run.End();
            Discharge.Run.End();
            _coreOpenSeconds = Definition.CoreOpenSeconds;
            _needsClosing = true;
            UpdateBodyTarget();
        }

        private float DamageCore(float amount)
        {
            var crackHp = Body.MaxHp / Definition.CrackStages;
            var floor = crackHp * (Definition.CrackStages - _coreCracks - 1);
            var remaining = Body.Hp - floor;
            var dealt = Body.TakeDamage(Mathf.Min(amount, remaining));
            if (amount >= remaining)
            {
                _coreCracks++;
                _coreOpenSeconds = 0f;
                _charge.StopRebound();
                UpdateBodyTarget();
                if (_coreCracks == Definition.CrackStages)
                {
                    Die();
                }
            }
            return dealt;
        }

        private void UpdateBodyTarget()
        {
            Body.HitRadius = IsCoreOpen ? Definition.CoreRadius : BodyRadius;
            Body.IsShielded = !IsCoreOpen;
        }

        private void Begin()
        {
            if (!(_state is DormantState))
            {
                return;
            }
            // The crew size counts when the fight starts and stays for the whole fight.
            var scale = _hpScale(_context.Targets.Count);
            Body.ScaleHp(scale);
            for (var i = 0; i < Anchors.Count; i++)
            {
                Anchors[i].ScaleHp(scale);
            }
            _extraTelegraph = Mathf.Min(Definition.RetryTelegraphMax, _losses() * Definition.RetryTelegraphStep);
            ChangeState(new AnchoredState(this));
        }

        // Prefers someone in the room: the others are out of its reach anyway.
        private bool TryPickTarget()
        {
            if (Body.Run.IsRunning && _context.Targets.IsValid(Target))
            {
                return true;
            }
            Target = _context.Targets.NearestInside(Body.Position, Arena.Area) ?? _context.Targets.Nearest(Body.Position);
            return Target != null;
        }

        private void LoseAnchor()
        {
            Body.Run.End();
            _follow = Array.Empty<AttackDef>();
            _followIndex = 0;
            _turnIn = 0f;
            if (AnchorsLeft == 0)
            {
                _anchorRest = 0f;
                ChangeState(new BreakingLooseState(this));
                return;
            }
            _anchorRest = CurrentTurn.AnchorRest;
            _partsChanged();
        }

        private void Die()
        {
            Body.Run.End();
            Discharge.Run.End();
            _coreOpenSeconds = 0f;
            ChangeState(new DefeatedState(this));
        }

        private void StartOver()
        {
            Rebuild();
            _partsChanged();
        }

        private void Rebuild()
        {
            var nest = new CreatureBody(Arena.Core, Definition.NestRadius, 0f, 180f);
            Body = new BossPart(Id, Id, _sceneId, nest, Definition.NestRadius, Definition.CoreHp) { IsShielded = true };
            Discharge = new RoomDischarge(Definition, Arena.Core);
            var anchors = new BossPart[Arena.Anchors.Count];
            for (var i = 0; i < anchors.Length; i++)
            {
                var mark = Arena.Anchors[i];
                var inwards = (Arena.Area.center - mark.Position).normalized;
                var body = new CreatureBody(mark.Position + inwards * Definition.AnchorInset, Definition.AnchorRadius, 0f, 180f);
                var towardAnchor = (body.Position - Arena.Core).normalized;
                anchors[i] = new BossPart($"{Id}:{mark.Id}", Id, _sceneId, body, Definition.AnchorRadius, Definition.AnchorHp)
                {
                    HitSegmentEnd = Arena.Core + towardAnchor * Definition.NestRadius
                };
            }
            Anchors = anchors;
            Target = null;
            _charge.StopRebound();
            LastImpact = null;
            _anchorRest = 0f;
            _turnIn = 0f;
            _follow = Array.Empty<AttackDef>();
            _followIndex = 0;
            _needsClosing = false;
            _coreCracks = 0;
            _emptySeconds = 0f;
            _coreOpenSeconds = 0f;
            _state = new DormantState(this);
        }

        private BossPart FindTarget(string id)
        {
            if (IsDefeated)
            {
                return null;
            }
            if (Body.Id == id)
            {
                return Body;
            }
            for (var i = 0; _state.HasAnchors && i < Anchors.Count; i++)
            {
                if (Anchors[i].Id == id && Anchors[i].Hp > 0f)
                {
                    return Anchors[i];
                }
            }
            return null;
        }
    }
}
