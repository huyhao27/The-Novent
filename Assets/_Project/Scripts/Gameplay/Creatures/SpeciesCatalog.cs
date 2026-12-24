using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Species by id, joined with their behaviours on first use.</summary>
    public sealed class SpeciesCatalog
    {
        private readonly IContentDatabase _content;
        private readonly BehaviorRegistry _registry;
        private readonly Dictionary<string, CreatureSpecies> _species = new();

        public SpeciesCatalog(IContentDatabase content, BehaviorRegistry registry)
        {
            _content = content;
            _registry = registry;
        }

        public CreatureSpecies Get(string speciesId)
        {
            if (!_species.TryGetValue(speciesId, out var species))
            {
                var definition = _content.Creatures.Get(speciesId);
                var profileId = _content.RequireRow("CreatureDefinition", speciesId).Text("AIProfileID");
                var profile = _content.RequireRow("AIProfile", profileId);
                species = new CreatureSpecies(
                    definition,
                    _registry.Resolve(definition.Ai.Behaviors),
                    profile.Text("TargetStrategy"),
                    profile.Float("RetargetInterval"));
                _species.Add(speciesId, species);
            }
            return species;
        }
    }
}
