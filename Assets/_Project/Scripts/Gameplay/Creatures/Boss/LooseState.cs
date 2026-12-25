using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Phase 2: chases and lunges. Its core opens after a lunge that hit nobody, and for longer when the
    /// room core's blast catches it.
    /// </summary>
    public sealed class LooseState : BossState
    {
        private float _lungeIn;
        private bool _isLungeJudged;

        public LooseState(BossFight fight)
            : base(fight)
        {
        }

        public override int Phase => 2;

        public override bool CanCoreOpen => true;

        public override void Enter()
        {
            var body = Fight.Body.Body;
            body.Radius = Fight.Settings.LooseRadius;
            body.TurnSpeed = Fight.Definition.Movement.TurnSpeed;
            body.Position = Fight.Arena.Core + Fight.Settings.NestExit;
            Fight.Body.BaseMood = CreatureMood.Chasing;
            Fight.Discharge.ChargeSeconds = Fight.Settings.FirstDischargeDelay;
            _lungeIn = Fight.Settings.FirstAttackDelay;
        }

        public override void Step(float deltaTime)
        {
            _lungeIn = StepTimer.CountDown(_lungeIn, deltaTime);
            if (Fight.StunSeconds > 0f)
            {
                Fight.StunSeconds = StepTimer.CountDown(Fight.StunSeconds, deltaTime);
                Fight.Body.Body.Stop();
            }
            else
            {
                Hunt(deltaTime);
            }

            Fight.Body.BaseMood = Fight.StunSeconds > 0f ? CreatureMood.Stasis : CreatureMood.Chasing;
            if (Fight.StepDischarge(deltaTime))
            {
                Fight.Body.Run.End();
                Fight.StunSeconds = Fight.Definition.BaitedOpenSeconds;
                Fight.OpenCore(Fight.Definition.BaitedOpenSeconds);
            }
        }

        private void Hunt(float deltaTime)
        {
            var body = Fight.Body.Body;
            var run = Fight.Body.Run;
            var distance = Fight.TargetDistance;
            if (!run.IsRunning && _lungeIn <= 0f && distance <= Fight.Definition.Lunge.MaxRange)
            {
                run.Begin(Fight.Definition.Lunge, body.Facing);
                _lungeIn = Fight.Definition.LungeInterval;
                _isLungeJudged = false;
            }

            if (run.IsRunning)
            {
                Fight.StepBodyAttack(deltaTime);
                JudgeLunge(run);
            }
            else if (distance > Fight.Settings.ChaseStopDistance)
            {
                var arena = Fight.Arena;
                var pillar = arena.CoreRadius > 0f ? arena.CoreRadius + body.Radius + Fight.Settings.PillarClearance : 0f;
                var direction = PillarDetour.Direction(body.Position, Fight.Target.Position, arena.Core, pillar);
                body.Slide(Fight.Geometry, direction * (Fight.Definition.Movement.ChaseSpeed * deltaTime), deltaTime);
                body.FacingDegrees = CreatureBody.AngleOf(direction);
            }
            else
            {
                body.Stop();
            }
            body.ClampInside(Fight.Arena.Area);
        }

        // Known as soon as the rush is over: a miss leaves it stuck with the core open for the whole recovery.
        private void JudgeLunge(AttackRun run)
        {
            if (_isLungeJudged || run.Phase != AttackPhase.Recovery)
            {
                return;
            }
            _isLungeJudged = true;
            if (!run.HasHitAnyone)
            {
                run.RecoverySeconds = Fight.Definition.MissedLungeOpenSeconds;
                Fight.OpenCore(Fight.Definition.MissedLungeOpenSeconds);
            }
        }
    }
}
