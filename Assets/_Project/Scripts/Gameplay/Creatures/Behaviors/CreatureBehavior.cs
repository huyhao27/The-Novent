using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// One thing a species can do. Instances are shared by every animal that has the module, so they keep
    /// no state: everything about an animal is in Creature. Each method returns true when it took care of
    /// the matter and later modules should not run.
    /// </summary>
    public abstract class CreatureBehavior
    {
        /// <summary>Changes what the animal is up to. True ends its step.</summary>
        public virtual bool Decide(Creature creature, CreatureContext context, float deltaTime)
        {
            return false;
        }

        /// <summary>Moves the animal according to its mode.</summary>
        public virtual bool Act(Creature creature, CreatureContext context, float deltaTime)
        {
            return false;
        }

        /// <summary>It noticed its target.</summary>
        public virtual bool ReactToSight(Creature creature, CreatureContext context)
        {
            return false;
        }

        /// <summary>It was hurt, killed, caught, let slip, or woke up. The culprit may be null.</summary>
        public virtual bool ReactToHarm(Creature creature, IFlyer culprit, CreatureContext context)
        {
            return false;
        }
    }
}
