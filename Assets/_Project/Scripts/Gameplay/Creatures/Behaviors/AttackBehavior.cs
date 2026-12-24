using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>While chasing, starts an attack as soon as one is ready, in range and nothing is in between.</summary>
    public sealed class AttackBehavior : CreatureBehavior
    {
        public override bool Decide(Creature creature, CreatureContext context, float deltaTime)
        {
            if (creature.Mode != CreatureMode.Chasing)
            {
                return false;
            }
            var prey = creature.Awareness.Target.Position;
            return context.Geometry.HasLineOfSight(creature.Body.Position, prey)
                && creature.Attacks.TryBegin(Vector2.Distance(creature.Body.Position, prey), creature.Body, creature.Random);
        }
    }
}
