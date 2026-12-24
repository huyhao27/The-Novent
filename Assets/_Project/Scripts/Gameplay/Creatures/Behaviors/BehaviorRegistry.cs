using System.Collections.Generic;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Behaviour classes by their id in AIProfile.csv. A new species is table rows; only a new way of
    /// acting needs a class, registered here.
    /// </summary>
    public sealed class BehaviorRegistry
    {
        private readonly Dictionary<string, CreatureBehavior> _behaviors = new();

        public static BehaviorRegistry CreateDefault()
        {
            var registry = new BehaviorRegistry();
            registry.Register(BehaviorIds.Idle, new WanderBehavior(isWatching: false));
            registry.Register(BehaviorIds.Patrol, new WanderBehavior(isWatching: true));
            registry.Register(BehaviorIds.Flee, new FleeBehavior());
            registry.Register(BehaviorIds.GroupAlert, new GroupAlertBehavior());
            registry.Register(BehaviorIds.Chase, new ChaseBehavior());
            registry.Register(BehaviorIds.Attack, new AttackBehavior());
            registry.Register(BehaviorIds.Return, new ReturnBehavior());
            return registry;
        }

        public void Register(string id, CreatureBehavior behavior)
        {
            _behaviors.Add(id, behavior);
        }

        /// <summary>Keeps the order of the table: earlier modules react first.</summary>
        public IReadOnlyList<CreatureBehavior> Resolve(IReadOnlyList<string> ids)
        {
            var resolved = new CreatureBehavior[ids.Count];
            for (var i = 0; i < ids.Count; i++)
            {
                if (!_behaviors.TryGetValue(ids[i], out resolved[i]))
                {
                    throw new KeyNotFoundException($"AIProfile asks for behaviour '{ids[i]}', which no class provides.");
                }
            }
            return resolved;
        }
    }
}
