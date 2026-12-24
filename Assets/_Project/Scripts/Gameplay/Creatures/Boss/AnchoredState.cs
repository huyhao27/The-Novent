using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Phase 1: stuck in its nest it sweeps around itself and calls Sting Krill until the three anchors are gone.</summary>
    public sealed class AnchoredState : BossState
    {
        private float _sweepIn;
        private float _summonIn;

        public AnchoredState(BossFight fight)
            : base(fight)
        {
        }

        public override int Phase => 1;

        public override bool HasAnchors => true;

        public override void Enter()
        {
            _sweepIn = Fight.Settings.FirstAttackDelay;
            _summonIn = Fight.Definition.SummonInterval;
            Fight.Body.BaseMood = CreatureMood.Alert;
        }

        public override void Step(float deltaTime)
        {
            _sweepIn = StepTimer.CountDown(_sweepIn, deltaTime);
            CallHelp(deltaTime);

            var definition = Fight.Definition;
            var run = Fight.Body.Run;
            if (!run.IsRunning && _sweepIn <= 0f && Fight.TargetDistance <= definition.Sweep.MaxRange)
            {
                // It reaches around the core it is coiled on, so the core does not shield anyone.
                run.Begin(definition.Sweep, Fight.Body.Facing, ignoresSight: true);
                _sweepIn = definition.SweepInterval;
            }
            Fight.StepBodyAttack(deltaTime);
        }

        private void CallHelp(float deltaTime)
        {
            var definition = Fight.Definition;
            if (definition.SummonCount == 0)
            {
                return;
            }
            _summonIn = StepTimer.CountDown(_summonIn, deltaTime);
            if (_summonIn > 0f)
            {
                return;
            }
            _summonIn = definition.SummonInterval;
            var count = Mathf.Min(definition.SummonCount, definition.SummonCap - Fight.Summons.AliveCount);
            if (count > 0)
            {
                Fight.Summons.Summon(
                    definition.SummonSpeciesId, count, Fight.Arena.Core + Fight.Settings.SummonPoint, Fight.Arena.Area);
            }
        }
    }
}
