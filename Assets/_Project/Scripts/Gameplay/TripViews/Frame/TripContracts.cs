using Novent.Core;
using Novent.Core.Pooling;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The services the trip views read. Looked up once: a missing module fails here by name.</summary>
    public sealed class TripContracts
    {
        public TripContracts()
        {
            Expedition = Services.Get<IExpedition>();
            Map = Services.Get<ITripMap>();
            Simulation = Services.Get<ISimulation>();
            Flyers = Services.Get<IFlyers>();
            Pods = Services.Get<IRescuePods>();
            Creatures = Services.Get<ICreatures>();
            Gear = Services.Get<IGear>();
            Hazards = Services.Get<IHazards>();
            Content = Services.Get<IContentDatabase>();
            Factory = Services.Get<IVisualFactory>();
            Catalog = Services.Get<IVisualCatalog>();
            Camera = Services.Get<ICameraRig>();
            Pool = Services.Get<PoolService>();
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

        public IVisualFactory Factory { get; }

        public IVisualCatalog Catalog { get; }

        public ICameraRig Camera { get; }

        public PoolService Pool { get; }
    }
}
