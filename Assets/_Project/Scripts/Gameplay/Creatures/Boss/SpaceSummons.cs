using System;
using Novent.Core.Rng;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Puts called Driftlife into the boss' space, already angry and unable to leave the room.</summary>
    public sealed class SpaceSummons : IBossSummons
    {
        private readonly CreatureSpace _space;
        private readonly CreatureSpawner _spawner;
        private readonly SeededRandom _random;
        private readonly Action _changed;
        private int _calls;

        public SpaceSummons(CreatureSpace space, CreatureSpawner spawner, SeededRandom random, Action changed)
        {
            _space = space;
            _spawner = spawner;
            _random = random;
            _changed = changed;
        }

        public int AliveCount => _space.CountConfined();

        public void Summon(string speciesId, int count, Vector2 position, Rect room)
        {
            var before = _space.Creatures.Count;
            _calls++;
            _spawner.Spawn(_space, new CreatureSite($"boss-call-{_calls}", speciesId, position, count), _random, room);
            for (var i = before; i < _space.Creatures.Count; i++)
            {
                var creature = _space.Creatures[i];
                creature.SetMode(CreatureMode.Alert, creature.Species.Definition.Ai.AggroDelay);
            }
            _changed();
        }

        public void Clear()
        {
            _space.RemoveConfined();
            _changed();
        }
    }
}
