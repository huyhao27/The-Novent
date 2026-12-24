namespace Novent.Gameplay.Creatures
{
    /// <summary>Coiled around the room core until someone comes in or shoots it.</summary>
    public sealed class DormantState : BossState
    {
        public DormantState(BossFight fight)
            : base(fight)
        {
        }

        public override int Phase => 1;

        public override bool IsFighting => false;

        public override bool HasAnchors => true;
    }
}
