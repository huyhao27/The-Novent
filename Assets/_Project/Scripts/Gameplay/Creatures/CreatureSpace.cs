using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Everything alive in one space of the trip. It stays as it was while the crew is in the other space,
    /// so wounds and empty nests are still there on the way back.
    /// </summary>
    public sealed class CreatureSpace
    {
        private readonly List<CreatureGroup> _groups = new();
        private readonly List<Creature> _creatures = new();
        private readonly CreatureContext _context;

        public CreatureSpace(string sceneId, IMapGeometry geometry, FlyerTargets targets, AttackRunner attacks, CreaturesSettings settings,
            Vector2? airlock = null, float emberRadius = 0f)
        {
            SceneId = sceneId;
            Geometry = geometry;
            _context = new CreatureContext(new CreatureNavigation(geometry, settings.Navigation, airlock, emberRadius), _groups, targets, attacks, settings);
        }

        public string SceneId { get; }

        public IMapGeometry Geometry { get; }

        public CreatureContext Context => _context;

        public IReadOnlyList<Creature> Creatures => _creatures;

        /// <summary>Null when this space has no boss room, or its boss was beaten in an earlier trip.</summary>
        public BossFight Boss { get; set; }

        public void Add(CreatureGroup group)
        {
            _groups.Add(group);
            _context.Navigation.Finder.Prepare(group.Species.Definition.Stats.CollisionRadius);
            _creatures.AddRange(group.Members);
        }

        public void Remove(Creature creature)
        {
            creature.Leave();
            _creatures.Remove(creature);
            creature.Group.Remove(creature);
            if (creature.Group.Members.Count == 0)
            {
                _groups.Remove(creature.Group);
            }
        }

        /// <summary>Removes every group that is locked into a room, i.e. what the boss called.</summary>
        public void RemoveConfined()
        {
            for (var i = _creatures.Count - 1; i >= 0; i--)
            {
                if (_creatures[i].Group.Confinement.HasValue)
                {
                    Remove(_creatures[i]);
                }
            }
        }

        public int CountConfined()
        {
            var count = 0;
            for (var i = 0; i < _creatures.Count; i++)
            {
                count += _creatures[i].Group.Confinement.HasValue ? 1 : 0;
            }
            return count;
        }

        public Creature Find(string id)
        {
            for (var i = 0; i < _creatures.Count; i++)
            {
                if (_creatures[i].Id == id)
                {
                    return _creatures[i];
                }
            }
            return null;
        }

        /// <summary>Beams do not reach across a portal.</summary>
        public void ReleaseAll()
        {
            for (var i = 0; i < _creatures.Count; i++)
            {
                _creatures[i].Release();
            }
        }

        public void Step(float deltaTime)
        {
            for (var i = 0; i < _creatures.Count; i++)
            {
                _creatures[i].Body.BeginStep();
                _creatures[i].UpdateSleep(_context);
            }
            for (var i = 0; i < _groups.Count; i++)
            {
                _groups[i].UpdateFormation();
            }
            for (var i = 0; i < _creatures.Count; i++)
            {
                if (!_creatures[i].IsAsleep)
                {
                    _creatures[i].Step(_context, deltaTime);
                }
            }
        }

        /// <summary>After everyone moved, the boss included.</summary>
        public void KeepGroupsApart()
        {
            for (var i = 0; i < _groups.Count; i++)
            {
                _groups[i].KeepApart(Geometry, _context.Navigation.Geometry);
            }
        }
    }
}
