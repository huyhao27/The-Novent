using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Swimming behind the group's leader (combat-driftlife 2.8 rule 45): CohesionWeight pulls to the own
    /// place behind it, AlignmentWeight keeps its heading, the rest is the animal's own goal.
    /// </summary>
    public static class Formation
    {
        public static void Follow(Creature creature, CreatureContext context, float deltaTime)
        {
            var definition = creature.Species.Definition;
            var population = definition.Population;
            var schooling = context.Settings.Schooling;
            var position = creature.Body.Position;
            var heading = creature.Leader.Body.Facing;
            var toPlace = PlaceBehindLeader(creature, schooling) - position;
            var distance = toPlace.magnitude;
            var behind = Vector2.Dot(toPlace, heading);
            var isLost = distance > population.GroupRadius * schooling.LostShare;

            // Ahead of its place it slows down and waits, only correcting sideways: turning back would tangle the school.
            var pull = isLost || behind > 0f ? toPlace : toPlace - heading * behind;
            var pullWeight = distance > 0f && population.SeparationDistance > 0f
                ? population.CohesionWeight * Mathf.Min(1f, distance / population.SeparationDistance) / distance
                : 0f;
            var headingWeight = isLost ? 0f : population.AlignmentWeight;
            var ownWeight = 1f - Mathf.Max(population.CohesionWeight, population.AlignmentWeight);
            var toGoal = (creature.Roaming.Goal.Value - position).normalized;

            var direction = pull * pullWeight + heading * headingWeight + toGoal * ownWeight;
            var pace = Mathf.Clamp(
                1f + schooling.CatchUpPerUnit * (isLost ? distance : behind), schooling.MinPace, schooling.MaxPace);
            creature.Motor.Move(direction, definition.Movement.DriftSpeed * pace, context.Navigation, deltaTime);
        }

        private static Vector2 PlaceBehindLeader(Creature creature, SchoolingSettings schooling)
        {
            var spacing = creature.Species.Definition.Population.SeparationDistance;
            var own = creature.Roaming.PersonalPlace;
            var row = (creature.Rank + 1) / 2;
            var file = creature.Rank % 2 == 1 ? schooling.FileOffset : -schooling.FileOffset;
            var back = spacing * (schooling.RowStep * row + own.x * schooling.ScatterAlong + schooling.FirstRow);
            var aside = spacing * (file * Mathf.Sqrt(row) + own.y * schooling.ScatterAcross);
            var heading = creature.Leader.Body.Facing;
            return creature.Leader.Body.Position - heading * back + new Vector2(-heading.y, heading.x) * aside;
        }
    }
}
