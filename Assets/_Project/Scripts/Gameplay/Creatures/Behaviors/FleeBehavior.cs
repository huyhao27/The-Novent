using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Swims away for a while, then rests or goes on drifting where it ended up.</summary>
    public sealed class FleeBehavior : CreatureBehavior
    {
        public override bool Act(Creature creature, CreatureContext context, float deltaTime)
        {
            switch (creature.Mode)
            {
                case CreatureMode.Fleeing:
                    Flee(creature, context, deltaTime);
                    return true;
                case CreatureMode.Resting:
                    creature.Body.Stop();
                    if (creature.ModeSeconds <= 0f)
                    {
                        creature.SetMode(CreatureMode.Calm);
                    }
                    return true;
                default:
                    return false;
            }
        }

        public override bool ReactToSight(Creature creature, CreatureContext context)
        {
            return Scatter(creature);
        }

        public override bool ReactToHarm(Creature creature, IFlyer culprit, CreatureContext context)
        {
            return Scatter(creature);
        }

        private static void Flee(Creature creature, CreatureContext context, float deltaTime)
        {
            var body = creature.Body;
            var definition = creature.Species.Definition;
            var threat = creature.Awareness.Target;
            var away = threat != null ? body.Position - threat.Position : body.Facing;
            creature.Motor.Move(away, definition.Movement.FleeSpeed, context.Navigation, deltaTime);
            if (creature.ModeSeconds > 0f)
            {
                return;
            }
            creature.Roaming.SettleAt(body.Position);
            var rest = definition.Ai.FleeRestSeconds;
            creature.SetMode(rest > 0f ? CreatureMode.Resting : CreatureMode.Calm, rest);
        }

        private static bool Scatter(Creature creature)
        {
            var seconds = creature.Species.Definition.Ai.FleeSeconds;
            if (!creature.Species.Definition.Stats.IsGroupFlee)
            {
                Start(creature, seconds);
                return true;
            }
            var members = creature.Group.Members;
            for (var i = 0; i < members.Count; i++)
            {
                Start(members[i], seconds);
            }
            return true;
        }

        private static void Start(Creature creature, float seconds)
        {
            if (creature.IsFree)
            {
                creature.SetMode(CreatureMode.Fleeing, seconds);
            }
        }
    }
}
