using System;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Player
{
    /// <summary>What a flyer senses and touches during a trip.</summary>
    public sealed class FlyerWorld
    {
        public FlyerWorld(
            IPlayerCommands commands, IInteractions interactions, ITripMap map, IHazards hazards, RescuePods pods)
        {
            Commands = commands ?? throw new ArgumentNullException(nameof(commands));
            Interactions = interactions ?? throw new ArgumentNullException(nameof(interactions));
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Hazards = hazards ?? throw new ArgumentNullException(nameof(hazards));
            Pods = pods ?? throw new ArgumentNullException(nameof(pods));
        }

        public IPlayerCommands Commands { get; }

        public IInteractions Interactions { get; }

        public ITripMap Map { get; }

        public IHazards Hazards { get; }

        public RescuePods Pods { get; }
    }
}
