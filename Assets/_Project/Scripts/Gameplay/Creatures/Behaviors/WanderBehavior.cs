using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Idle and Patrol: drifts around its home, in formation when it has a group. Patrol also watches for players.</summary>
    public sealed class WanderBehavior : CreatureBehavior
    {
        private readonly bool _isWatching;

        public WanderBehavior(bool isWatching)
        {
            _isWatching = isWatching;
        }

        public override bool Act(Creature creature, CreatureContext context, float deltaTime)
        {
            if (creature.Mode != CreatureMode.Calm)
            {
                return false;
            }
            var isNoticing = _isWatching && creature.Awareness.Notices(context.Geometry, deltaTime);
            Drift(creature, context, deltaTime);
            if (isNoticing)
            {
                creature.Species.ReactToSight(creature, context);
            }
            return true;
        }

        private static void Drift(Creature creature, CreatureContext context, float deltaTime)
        {
            var roaming = creature.Roaming;
            roaming.GoalSeconds = StepTimer.CountDown(roaming.GoalSeconds, deltaTime);
            var hasArrived = roaming.Goal.HasValue
                && Vector2.Distance(roaming.Goal.Value, creature.Body.Position) < context.Settings.WanderArrival;
            if (!roaming.Goal.HasValue || roaming.GoalSeconds <= 0f || hasArrived)
            {
                roaming.Goal = PickGoal(creature, context.Settings);
                roaming.GoalSeconds = creature.Random.Range(context.Settings.WanderMinSeconds, context.Settings.WanderMaxSeconds);
            }

            var population = creature.Species.Definition.Population;
            if (creature.Leader != null && (population.CohesionWeight > 0f || population.AlignmentWeight > 0f))
            {
                Formation.Follow(creature, context, deltaTime);
                return;
            }
            creature.Motor.MoveTo(roaming.Goal.Value, creature.Species.Definition.Movement.DriftSpeed, context.Geometry, deltaTime);
        }

        private static Vector2 PickGoal(Creature creature, CreaturesSettings settings)
        {
            var definition = creature.Species.Definition;
            var choices = definition.Population.AlignmentWeight > 0f ? settings.SchoolWanderChoices : 1;
            var best = creature.Roaming.Home;
            var bestAhead = float.NegativeInfinity;
            for (var i = 0; i < choices; i++)
            {
                var angle = creature.Random.Range(0f, Mathf.PI * 2f);
                var distance = creature.Random.Value01() * definition.Ai.PatrolRadius;
                var point = creature.Roaming.Home + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                var ahead = Vector2.Dot(point - creature.Body.Position, creature.Body.Facing);
                if (ahead > bestAhead)
                {
                    bestAhead = ahead;
                    best = point;
                }
            }
            return best;
        }
    }
}
