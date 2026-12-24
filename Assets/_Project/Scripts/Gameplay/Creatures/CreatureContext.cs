using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Creatures
{
    /// <summary>What an animal can perceive and use in its space.</summary>
    public sealed class CreatureContext
    {
        public CreatureContext(IMapGeometry geometry, IReadOnlyList<CreatureGroup> groups, FlyerTargets targets, AttackRunner attacks, CreaturesSettings settings)
        {
            Geometry = geometry;
            Groups = groups;
            Targets = targets;
            Attacks = attacks;
            Settings = settings;
        }

        public IMapGeometry Geometry { get; }

        public IReadOnlyList<CreatureGroup> Groups { get; }

        public FlyerTargets Targets { get; }

        public AttackRunner Attacks { get; }

        public CreaturesSettings Settings { get; }
    }
}
