using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Gameplay.Shared.Worlds;
using Novent.Gameplay.Map.Scenes;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Map
{
    /// <summary>Registers ITripMap: the belt and Cinder of the running trip, built from its seed.</summary>
    [Serializable]
    public sealed class MapModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(IContentFiles), typeof(IContentDatabase), typeof(IRequestChannel), typeof(ISimulation),
            typeof(IInteractions), typeof(IStorage), typeof(IEquipment), typeof(IStory), typeof(IStation),
            typeof(IExpedition), typeof(SaveService)
        };

        [NonSerialized] private TripMap _map;
        [NonSerialized] private MapRequests _requests;
        [NonSerialized] private MapInteractions _interactions;
        [NonSerialized] private WorldSection<MapDaySaveData> _section;
        [NonSerialized] private WorldSection<MapFogSaveData> _fogSection;
        [NonSerialized] private MapScout _scout;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var requests = Services.Get<IRequestChannel>();
            var simulation = Services.Get<ISimulation>();
            var builder = new MapBuilder(Services.Get<IContentFiles>(), Services.Get<IContentDatabase>());
            _map = new TripMap(
                builder,
                Services.Get<IStorage>(),
                Services.Get<IEquipment>(),
                Services.Get<IStory>(),
                Services.Get<IStation>(),
                Find<IFlyers>,
                simulation.StepSeconds,
                () => Find<IExpedition>()?.NextTrip);
            _requests = new MapRequests(_map, requests, Find<IFlyers>);
            _interactions = new MapInteractions(_map, requests);
            simulation.Add(_map);
            Services.Get<IInteractions>().AddProvider(_interactions);
            Services.Get<IExpedition>().AddParticipant(_map);
            Services.Register<ITripMap>(_map);
            _section = new WorldSection<MapDaySaveData>(
                Services.Get<SaveService>(), MapDaySaveData.Key, _map.Capture, _map.Restore);
            var fog = new MapFog();
            _scout = new MapScout(_map, Services.Get<IStation>(), Find<IFlyers>, fog, builder.RevealRadius, builder.Regions);
            simulation.Add(_scout);
            Services.Register<IMapFog>(fog);
            _fogSection = new WorldSection<MapFogSaveData>(
                Services.Get<SaveService>(), MapFogSaveData.Key, fog.Capture, fog.Restore);
        }

        public void Uninstall()
        {
            Services.Unregister<ITripMap>();
            Services.Unregister<IMapFog>();
            if (_map == null)
            {
                return;
            }

            // Uninstall may run in any order at shutdown.
            Find<IExpedition>()?.RemoveParticipant(_map);
            Find<IInteractions>()?.RemoveProvider(_interactions);
            Find<ISimulation>()?.Remove(_map);
            _section.Dispose();
            _fogSection.Dispose();
            Find<ISimulation>()?.Remove(_scout);
            _requests.Dispose();
            _map.Dispose();
            _requests = null;
            _interactions = null;
            _map = null;
            _scout = null;
        }

        // Player installs after the map because it needs ITripMap, so flyers are looked up when they are needed.
        private static T Find<T>() where T : class
        {
            return Services.TryGet<T>(out T service) ? service : null;
        }
    }
}
