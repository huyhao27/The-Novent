using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Creatures
{
    /// <summary>What an animal can perceive and use in its space.</summary>
    public sealed class CreatureContext
    {
        public CreatureContext(CreatureNavigation navigation, IReadOnlyList<CreatureGroup> groups, FlyerTargets targets, AttackRunner attacks, CreaturesSettings settings)
        {
            Navigation = navigation;
            HeldNavigation = navigation.Geometry == navigation.World
                ? navigation : new CreatureNavigation(navigation.World, settings.Navigation);
            Groups = groups;
            Targets = targets;
            Attacks = attacks;
            Settings = settings;
        }

        public CreatureNavigation Navigation { get; }

        public CreatureNavigation HeldNavigation { get; }

        public IMapGeometry Geometry => Navigation.World;

        public IReadOnlyList<CreatureGroup> Groups { get; }

        public FlyerTargets Targets { get; }

        public AttackRunner Attacks { get; }

        public CreaturesSettings Settings { get; }
    }
}
