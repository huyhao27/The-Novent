using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Turns on a player after a warning moment, follows, and gives up when they get away or stay hidden.</summary>
    public sealed class ChaseBehavior : CreatureBehavior
    {
        public override bool Decide(Creature creature, CreatureContext context, float deltaTime)
        {
            return creature.Mode switch
            {
                CreatureMode.Alert => Threaten(creature, deltaTime),
                CreatureMode.Chasing => GivesUp(creature, context, deltaTime),
                _ => false
            };
        }

        public override bool Act(Creature creature, CreatureContext context, float deltaTime)
        {
            if (creature.Mode != CreatureMode.Chasing)
            {
                return false;
            }
            var prey = creature.Awareness.Target.Position;
            var isInSight = context.Geometry.HasLineOfSight(creature.Body.Position, prey);
            if (isInSight && !context.Navigation.IsInsideAirlock(prey, creature.Body.Radius)
                && Vector2.Distance(creature.Body.Position, prey) <= context.Settings.StandOffDistance)
            {
                creature.Motor.Circle(prey, context.Navigation.Geometry, deltaTime);
            }
            else
            {
                creature.Motor.MoveTo(prey, creature.Species.Definition.Movement.ChaseSpeed, context.Navigation, deltaTime);
            }
            return true;
        }

        public override bool ReactToSight(Creature creature, CreatureContext context)
        {
            if (!creature.Species.IsTerritorial || creature.Awareness.IsTargetBeyondReach(creature.Group.Anchor))
            {
                return false;
            }
            creature.SetMode(CreatureMode.Alert, creature.Species.Definition.Ai.AggroDelay);
            return true;
        }

        public override bool ReactToHarm(Creature creature, IFlyer culprit, CreatureContext context)
        {
            creature.Awareness.Blame(culprit);
            if (creature.Mode != CreatureMode.Alert && creature.Mode != CreatureMode.Chasing)
            {
                creature.SetMode(CreatureMode.Alert, creature.Species.Definition.Ai.AggroDelay);
            }
            return true;
        }

        private static bool Threaten(Creature creature, float deltaTime)
        {
            var awareness = creature.Awareness;
            creature.Body.Stop();
            if (awareness.Target == null)
            {
                creature.SetMode(CreatureMode.Returning);
                return true;
            }
            creature.Body.TurnTowards(awareness.Target.Position - creature.Body.Position, deltaTime);
            if (creature.Species.IsTerritorial && awareness.IsTargetBeyondReach(creature.Group.Anchor))
            {
                creature.SetMode(CreatureMode.Returning);
            }
            else if (creature.ModeSeconds <= 0f)
            {
                awareness.ForgetLoss();
                creature.SetMode(CreatureMode.Chasing);
            }
            return true;
        }

        private static bool GivesUp(Creature creature, CreatureContext context, float deltaTime)
        {
            var awareness = creature.Awareness;
            if (awareness.Target == null)
            {
                creature.SetMode(CreatureMode.Returning);
                return true;
            }
            // Animals called into a room fight until it is over.
            if (creature.Group.Confinement.HasValue)
            {
                return false;
            }
            var ai = creature.Species.Definition.Ai;
            var isHidden = ai.NeedsLineOfSight
                && !context.Geometry.HasLineOfSight(creature.Body.Position, awareness.Target.Position);
            var isFar = awareness.IsTargetBeyondReach(creature.Group.Anchor);
            awareness.FarSeconds = isFar ? awareness.FarSeconds + deltaTime : 0f;
            awareness.UnseenSeconds = isHidden ? awareness.UnseenSeconds + deltaTime : 0f;
            if ((isFar && StepTimer.HasReached(awareness.FarSeconds, ai.DisengageDelay))
                || awareness.UnseenSeconds > ai.MemorySeconds + StepTimer.Tolerance
                || creature.Motor.IsGivingUp)
            {
                creature.SetMode(CreatureMode.Returning);
                return true;
            }
            return false;
        }
    }
}
