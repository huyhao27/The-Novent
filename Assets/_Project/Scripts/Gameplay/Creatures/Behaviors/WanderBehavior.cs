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
            if (!roaming.Goal.HasValue || roaming.GoalSeconds <= 0f || hasArrived || creature.Motor.StuckSeconds > 0f)
            {
                creature.Motor.ForgiveStuck();
                roaming.Goal = PickGoal(creature, context);
                roaming.GoalSeconds = creature.Random.Range(context.Settings.WanderMinSeconds, context.Settings.WanderMaxSeconds);
            }

            var population = creature.Species.Definition.Population;
            if (creature.Leader != null && (population.CohesionWeight > 0f || population.AlignmentWeight > 0f))
            {
                Formation.Follow(creature, context, deltaTime);
                return;
            }
            creature.Motor.MoveTo(roaming.Goal.Value, creature.Species.Definition.Movement.DriftSpeed, context.Navigation, deltaTime);
        }

        // Best is a place it can swim straight to; among those a school takes the one farthest ahead, others the first.
        private static Vector2 PickGoal(Creature creature, CreatureContext context)
        {
            var definition = creature.Species.Definition;
            var body = creature.Body;
            var isSchooling = definition.Population.AlignmentWeight > 0f;
            var choices = isSchooling ? context.Settings.SchoolWanderChoices : context.Settings.WanderChoices;
            var best = creature.Roaming.Home;
            var bestAhead = float.NegativeInfinity;
            var isBestClear = false;
            for (var i = 0; i < choices; i++)
            {
                var angle = creature.Random.Range(0f, Mathf.PI * 2f);
                var distance = creature.Random.Value01() * definition.Ai.PatrolRadius;
                var point = creature.Roaming.Home + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                if (context.Navigation.IsInsideAirlock(point, body.Radius))
                {
                    continue;
                }
                var ahead = isSchooling ? Vector2.Dot(point - body.Position, body.Facing) : 0f;
                var isClear = context.Navigation.Water.IsClear(body.Position, point, body.Radius);
                if (isClear == isBestClear ? ahead > bestAhead : isClear)
                {
                    bestAhead = ahead;
                    isBestClear = isClear;
                    best = point;
                }
            }
            return best;
        }
    }
}
