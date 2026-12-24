using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Creatures
{
    /// <summary>A species' numbers with the behaviours its AIProfile asks for. Shared by all its animals; holds no state.</summary>
    public sealed class CreatureSpecies
    {
        private const string OnSight = "OnSight";
        private const string RecentAttacker = "RecentAttacker";

        private readonly IReadOnlyList<CreatureBehavior> _behaviors;

        /// <param name="targetStrategy">AIProfile.TargetStrategy: Nearest or RecentAttacker.</param>
        public CreatureSpecies(CreatureDef definition, IReadOnlyList<CreatureBehavior> behaviors, string targetStrategy, float retargetSeconds)
        {
            Definition = definition;
            _behaviors = behaviors;
            IsRetaliating = targetStrategy == RecentAttacker;
            RetargetSeconds = retargetSeconds;
            IsTerritorial = definition.Ai.AggroTrigger == OnSight;
            foreach (var module in definition.Ai.Behaviors)
            {
                IsDocile |= module == BehaviorIds.Idle;
                IsFleeing |= module == BehaviorIds.Flee;
            }
        }

        public CreatureDef Definition { get; }

        public float RetargetSeconds { get; }

        /// <summary>Goes for whoever hurt it, not for whoever is nearest.</summary>
        public bool IsRetaliating { get; }

        /// <summary>Defends its place against anyone it sees.</summary>
        public bool IsTerritorial { get; }

        /// <summary>Ignores players and lets the beam reel it in.</summary>
        public bool IsDocile { get; }

        public bool IsFleeing { get; }

        /// <summary>Speed it struggles with on the beam.</summary>
        public float StruggleSpeed => Definition.Movement.FleeSpeed > 0f ? Definition.Movement.FleeSpeed : Definition.Movement.ChaseSpeed;

        /// <summary>One step of a free animal: the first behaviour that decides something new ends it, otherwise one of them moves it.</summary>
        public void Think(Creature creature, CreatureContext context, float deltaTime)
        {
            for (var i = 0; i < _behaviors.Count; i++)
            {
                if (_behaviors[i].Decide(creature, context, deltaTime))
                {
                    return;
                }
            }
            for (var i = 0; i < _behaviors.Count; i++)
            {
                if (_behaviors[i].Act(creature, context, deltaTime))
                {
                    return;
                }
            }
        }

        public bool ReactToSight(Creature creature, CreatureContext context)
        {
            for (var i = 0; i < _behaviors.Count; i++)
            {
                if (_behaviors[i].ReactToSight(creature, context))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// The animal was hurt, killed, caught, let slip, or woke up. The culprit may be null.
        /// </summary>
        public void ReactToHarm(Creature creature, IFlyer culprit, CreatureContext context)
        {
            for (var i = 0; i < _behaviors.Count; i++)
            {
                if (_behaviors[i].ReactToHarm(creature, culprit, context))
                {
                    return;
                }
            }
        }
    }
}
