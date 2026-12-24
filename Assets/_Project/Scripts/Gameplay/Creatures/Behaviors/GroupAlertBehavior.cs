using System.Collections.Generic;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Harm to one angers the whole group and nearby groups of its species. The nth nearest turns n delays
    /// later, so they come one after another instead of as a wall.
    /// </summary>
    public sealed class GroupAlertBehavior : CreatureBehavior
    {
        private readonly List<Creature> _others = new();

        public override bool ReactToHarm(Creature creature, IFlyer culprit, CreatureContext context)
        {
            creature.Awareness.Blame(culprit);
            Alert(creature, 0f);
            var population = creature.Species.Definition.Population;
            if (!population.IsGroupAggro)
            {
                return true;
            }

            CollectOthers(creature, context.Groups, population.AlertRadius);
            var centre = creature.Body.Position;
            _others.Sort((a, b) =>
                (a.Body.Position - centre).sqrMagnitude.CompareTo((b.Body.Position - centre).sqrMagnitude));
            for (var i = 0; i < _others.Count; i++)
            {
                _others[i].Awareness.Blame(culprit);
                Alert(_others[i], (i + 1) * population.AlertDelay);
            }
            _others.Clear();
            return true;
        }

        private void CollectOthers(Creature creature, IReadOnlyList<CreatureGroup> groups, float radius)
        {
            for (var g = 0; g < groups.Count; g++)
            {
                var group = groups[g];
                var isNear = group == creature.Group || (group.Species == creature.Species
                    && Vector2.Distance(group.Anchor, creature.Group.Anchor) <= radius);
                for (var i = 0; isNear && i < group.Members.Count; i++)
                {
                    if (group.Members[i] != creature)
                    {
                        _others.Add(group.Members[i]);
                    }
                }
            }
        }

        private static void Alert(Creature creature, float delay)
        {
            var isAngry = creature.Mode == CreatureMode.Alert || creature.Mode == CreatureMode.Chasing;
            if (creature.IsFree && !isAngry)
            {
                creature.SetMode(CreatureMode.Alert, creature.Species.Definition.Ai.AggroDelay + delay);
            }
        }
    }
}
