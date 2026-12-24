using Novent.Gameplay.Shared.Creatures;

namespace Novent.Gameplay.Creatures
{
    /// <summary>The last anchor broke: nothing hurts it and it does not attack while it leaves the nest.</summary>
    public sealed class BreakingLooseState : BossState
    {
        private float _seconds;

        public BreakingLooseState(BossFight fight)
            : base(fight)
        {
        }

        public override int Phase => 2;

        public override void Enter()
        {
            _seconds = Fight.Definition.TransitionSeconds;
            Fight.Body.Run.End();
            Fight.Body.BaseMood = CreatureMood.Calm;
        }

        public override void Step(float deltaTime)
        {
            _seconds = StepTimer.CountDown(_seconds, deltaTime);
            if (_seconds <= 0f)
            {
                Fight.ChangeState(new LooseState(Fight));
            }
        }
    }
}
