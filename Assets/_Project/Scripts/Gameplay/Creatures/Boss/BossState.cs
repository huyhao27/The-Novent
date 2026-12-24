namespace Novent.Gameplay.Creatures
{
    /// <summary>One stage of the boss fight. BossFight runs exactly one at a time.</summary>
    public abstract class BossState
    {
        protected BossState(BossFight fight)
        {
            Fight = fight;
        }

        protected BossFight Fight { get; }

        /// <summary>1 = held by its anchors, 2 = loose.</summary>
        public abstract int Phase { get; }

        /// <summary>Someone is in there with it, so leaving starts it over.</summary>
        public virtual bool IsFighting => true;

        /// <summary>Anchors are up and can be shot.</summary>
        public virtual bool HasAnchors => false;

        /// <summary>The open core can be hurt.</summary>
        public virtual bool CanCoreOpen => false;

        public virtual void Enter()
        {
        }

        public virtual void Step(float deltaTime)
        {
        }
    }
}
