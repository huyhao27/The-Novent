using Novent.Gameplay.Shared.Creatures;

namespace Novent.Gameplay.Creatures
{
    /// <summary>The boss stays in its nest until the last tentacle breaks.</summary>
    public sealed class AnchoredState : BossState
    {
        public AnchoredState(BossFight fight) : base(fight)
        {
        }

        public override int Phase => 1;
        public override bool HasAnchors => true;

        public override void Enter()
        {
            Fight.Body.BaseMood = CreatureMood.Alert;
            Fight.StartPhase();
        }

        public override void Step(float deltaTime)
        {
            Fight.StepTurn(deltaTime);
        }
    }
}
