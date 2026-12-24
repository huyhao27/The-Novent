using Novent.Core.Rng;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Places groups. Every site and every animal has its own random stream and id, so all machines get
    /// the same animals and one more in a group changes nobody else.
    /// </summary>
    public sealed class CreatureSpawner
    {
        private readonly SpeciesCatalog _species;
        private readonly CreaturesSettings _settings;

        public CreatureSpawner(SpeciesCatalog species, CreaturesSettings settings)
        {
            _species = species;
            _settings = settings;
        }

        public void Spawn(CreatureSpace space, CreatureSite site, SeededRandom root, Rect? confinement = null)
        {
            var species = _species.Get(site.SpeciesId);
            var stats = species.Definition.Stats;
            var random = root.Fork(site.Id);
            var count = site.Count > 0 ? site.Count : random.Range(stats.MinGroupSize, stats.MaxGroupSize + 1);
            var group = new CreatureGroup(site.Id, species, site.Position) { Confinement = confinement };
            for (var i = 0; i < count; i++)
            {
                group.Add(Create(space, group, $"{site.Id}:{i}", root.Fork($"{site.Id}:{i}")));
            }
            space.Add(group);
        }

        private Creature Create(CreatureSpace space, CreatureGroup group, string id, SeededRandom random)
        {
            var definition = group.Species.Definition;
            var stats = definition.Stats;
            var position = Scatter(space.Geometry, group.Anchor, stats.CollisionRadius, random);
            var body = new CreatureBody(position, stats.CollisionRadius, definition.Movement.TurnSpeed, random.Range(-180f, 180f));
            return new Creature(id, space.SceneId, group, body, RollGrams(stats.MinWeightKg, stats.MaxWeightKg, random), random, _settings);
        }

        private Vector2 Scatter(IMapGeometry geometry, Vector2 centre, float radius, SeededRandom random)
        {
            for (var i = 0; i < _settings.ScatterTries; i++)
            {
                var angle = random.Range(0f, Mathf.PI * 2f);
                // The square root spreads them evenly over the circle instead of crowding the middle.
                var distance = Mathf.Sqrt(random.Value01()) * _settings.ScatterRadius;
                var point = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                if (geometry.IsFree(point, radius))
                {
                    return point;
                }
            }
            return centre;
        }

        // Weights are shown with two decimals of a kg, so they are rolled in tens of grams.
        private static int RollGrams(float minKg, float maxKg, SeededRandom random)
        {
            return Mathf.RoundToInt(random.Range(minKg, maxKg) * 100f) * 10;
        }
    }
}
