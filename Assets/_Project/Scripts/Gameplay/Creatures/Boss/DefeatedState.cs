namespace Novent.Gameplay.Creatures
{
    /// <summary>Its core broke. It never comes back.</summary>
    public sealed class DefeatedState : BossState
    {
        public DefeatedState(BossFight fight)
            : base(fight)
        {
        }

        public override int Phase => 2;

        public override bool IsFighting => false;
    }
}
