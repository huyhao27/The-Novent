using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Swims back to its anchor with the wounds it has, and drifts there again; where it cannot get through, it stays.</summary>
    public sealed class ReturnBehavior : CreatureBehavior
    {
        public override bool Act(Creature creature, CreatureContext context, float deltaTime)
        {
            if (creature.Mode != CreatureMode.Returning)
            {
                return false;
            }
            var anchor = creature.Group.Anchor;
            var isNoticing = creature.Awareness.Notices(context.Geometry, deltaTime);
            creature.Motor.MoveTo(anchor, creature.Species.Definition.Movement.ReturnSpeed, context.Navigation, deltaTime);
            if (isNoticing && creature.Species.ReactToSight(creature, context))
            {
                return true;
            }
            if (Vector2.Distance(anchor, creature.Body.Position) < context.Settings.HomeArrival)
            {
                creature.Roaming.SettleAt(anchor);
                creature.SetMode(CreatureMode.Calm);
            }
            else if (creature.Motor.IsGivingUp)
            {
                creature.Roaming.SettleAt(creature.Body.Position);
                creature.SetMode(CreatureMode.Calm);
            }
            return true;
        }
    }
}
