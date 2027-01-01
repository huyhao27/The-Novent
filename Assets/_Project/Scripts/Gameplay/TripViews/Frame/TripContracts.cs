using Novent.Core;
using Novent.Core.Pooling;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The services the trip views read. Looked up once: a missing module fails here by name.</summary>
    public sealed class TripContracts
    {
        public TripContracts()
        {
            Services.TryGet<IGameInput>(out var input);
            Input = input;
            Expedition = Services.Get<IExpedition>();
            Map = Services.Get<ITripMap>();
            Simulation = Services.Get<ISimulation>();
            Flyers = Services.Get<IFlyers>();
            Pods = Services.Get<IRescuePods>();
            Creatures = Services.Get<ICreatures>();
            Gear = Services.Get<IGear>();
            Hazards = Services.Get<IHazards>();
            Content = Services.Get<IContentDatabase>();
            Files = Services.Get<IContentFiles>();
            Factory = Services.Get<IVisualFactory>();
            Catalog = Services.Get<IVisualCatalog>();
            Camera = Services.Get<ICameraRig>();
            Film = Services.TryGet<ICameraFilm>(out var film) ? film : null;
            Pool = Services.Get<PoolService>();
            VipTrade = Services.TryGet<IVipTrade>(out var vip) ? vip : null;
            Interactions = Services.TryGet<IInteractions>(out var interactions) ? interactions : null;
            Commands = Services.TryGet<IPlayerCommands>(out var commands) ? commands : null;
        }

        public IExpedition Expedition { get; }

        public ITripMap Map { get; }

        public ISimulation Simulation { get; }

        public IFlyers Flyers { get; }

        public IRescuePods Pods { get; }

        public ICreatures Creatures { get; }

        public IGear Gear { get; }

        public IHazards Hazards { get; }

        public IContentDatabase Content { get; }

        public IContentFiles Files { get; }

        public IVisualFactory Factory { get; }

        public IVisualCatalog Catalog { get; }

        public ICameraRig Camera { get; }

        public ICameraFilm Film { get; }

        public PoolService Pool { get; }

        /// <summary>Null in scenes without the port.</summary>
        public IVipTrade VipTrade { get; }

        /// <summary>Null when nothing can be used here; only effects read it.</summary>
        public IInteractions Interactions { get; }

        /// <summary>Null without input; only effects read it.</summary>
        public IPlayerCommands Commands { get; }

        public IGameInput Input { get; }
    }
}
