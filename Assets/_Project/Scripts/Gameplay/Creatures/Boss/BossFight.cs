using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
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

        /// <param name="hpScale">HP factor for a crew size.</param>
        /// <param name="partsChanged">The list of targets is different now.</param>
        public BossFight(
            BossDef definition,
            BossArena arena,
            string sceneId,
            CreatureContext context,
            IBossSummons summons,
            Func<int, float> hpScale,
            Action partsChanged)
        {
            Definition = definition;
            Arena = arena;
            Summons = summons;
            _sceneId = sceneId;
            _context = context;
            _hpScale = hpScale;
            _partsChanged = partsChanged;
            Rebuild();
        }

        public BossDef Definition { get; }

        public BossArena Arena { get; }

        public IBossSummons Summons { get; }

        public BossSettings Settings => _context.Settings.Boss;

        public IMapGeometry Geometry => _context.Geometry;

        public BossPart Body { get; private set; }

        public IReadOnlyList<BossPart> Anchors { get; private set; }

        public RoomDischarge Discharge { get; private set; }

        /// <summary>Never null while a state steps.</summary>
        public IFlyer Target { get; private set; }

        public float TargetDistance { get; private set; }

        /// <summary>Knocked out by the room discharge.</summary>
        public float StunSeconds { get; set; }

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

        public bool IsStunned => StunSeconds > 0f;

        public Vector2 RoomCorePosition => Arena.Core;

        public float RoomCoreRange => Definition.Discharge.Radius;

        public bool IsRoomCoreReady => _state.CanCoreOpen && Discharge.IsReady;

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
                    dealt = Body.TakeDamage(amount);
                }
                if (Body.Hp <= 0f)
                {
                    Die();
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
            // An open core is the only part that counts, and it is smaller than the body.
            Body.HitRadius = IsCoreOpen ? Definition.CoreRadius : Body.Body.Radius;
            Body.IsShielded = !IsCoreOpen;
        }

        public void ChangeState(BossState next)
        {
            _state = next;
            next.Enter();
            _partsChanged();
        }

        /// <summary>A longer window already open is kept.</summary>
        public void OpenCore(float seconds)
        {
            _coreOpenSeconds = Mathf.Max(_coreOpenSeconds, seconds);
        }

        public void StepBodyAttack(float deltaTime)
        {
            if (Body.Run.IsRunning && !_context.Attacks.Step(Body.Run, Body.Body, Geometry, Target, Body.Id, deltaTime))
            {
                Body.Run.End();
            }
        }

        /// <summary>Returns true on the step the room core's blast catches the boss.</summary>
        public bool StepDischarge(float deltaTime)
        {
            return Discharge.Step(Body.Position, IsStunned, _context.Attacks, Geometry, Target, deltaTime);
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
            if (AnchorsLeft == 0)
            {
                ChangeState(new BreakingLooseState(this));
                return;
            }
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
            Summons.Clear();
            Rebuild();
            _partsChanged();
        }

        private void Rebuild()
        {
            var nest = new CreatureBody(Arena.Core, Settings.NestRadius, 0f, 180f);
            Body = new BossPart(Id, Id, _sceneId, nest, Settings.NestRadius, Definition.CoreHp) { IsShielded = true };
            Discharge = new RoomDischarge(Definition, Arena.Core);
            var anchors = new BossPart[Arena.Anchors.Count];
            for (var i = 0; i < anchors.Length; i++)
            {
                var mark = Arena.Anchors[i];
                var inwards = (Arena.Area.center - mark.Position).normalized;
                var body = new CreatureBody(mark.Position + inwards * Settings.AnchorInset, Definition.AnchorRadius, 0f, 180f);
                anchors[i] = new BossPart($"{Id}:{mark.Id}", Id, _sceneId, body, Definition.AnchorRadius, Definition.AnchorHp);
            }
            Anchors = anchors;
            Target = null;
            StunSeconds = 0f;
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
