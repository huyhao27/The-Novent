using System;
using System.Collections.Generic;
using UnityEngine;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.Gameplay.Expedition
{
    /// <summary>Registers trips. Map, Player, Gear, Hazards and Creatures join by adding a participant.</summary>
    [Serializable]
    public sealed class ExpeditionModule : IGameModule
    {
        // IDayCycleAuthority first: loading a world saved mid-trip spends the phase the day just restored.
        private static readonly Type[] s_required =
        {
            typeof(IDayCycleAuthority), typeof(IContentDatabase), typeof(IContentFiles), typeof(IRequestChannel),
            typeof(SaveService), typeof(IStory), typeof(IStationAccess), typeof(IStation), typeof(IStorageAuthority),
            typeof(IEquipmentAuthority), typeof(ISimulation), typeof(IInteractions)
        };

        [SerializeField] private RescueSettings _rescueSettings = new();

        [NonSerialized] private ExpeditionService _expedition;
        [NonSerialized] private WaysHome _waysHome;
        [NonSerialized] private WorldSection<ExpeditionSaveData> _section;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var content = Services.Get<IContentDatabase>();
            var requests = Services.Get<IRequestChannel>();
            var equipment = Services.Get<IEquipmentAuthority>();
            var door = new RoundDoor(DoorNumbers.Load(Services.Get<IContentFiles>()));
            _waysHome = new WaysHome(Find<ITripMap>, requests, RecallNumbers.Load(Services.Get<IContentFiles>()), door);
            Services.Register(door);
            _expedition = new ExpeditionService(
                content,
                requests,
                Services.Get<IDayCycleAuthority>(),
                Services.Get<IStory>(),
                Services.Get<IStationAccess>(),
                equipment,
                new TripLoot(content, Services.Get<IStorageAuthority>(), equipment),
                _waysHome,
                new TripCrew(() => Services.Get<INetSession>(), Find<ITripMap>, Find<IFlyers>, Find<IGearAuthority>, Find<IRescuePods>),
                Services.Get<IStation>(), _rescueSettings);
            _section = new WorldSection<ExpeditionSaveData>(
                Services.Get<SaveService>(), ExpeditionSaveData.Key, _expedition.Capture, _expedition.Restore);
            Services.Get<ISimulation>().Add(_expedition);
            Services.Get<IInteractions>().AddProvider(_waysHome);
            Services.Register<IExpedition>(_expedition);
            Services.Register<ITripMirror>(_expedition);
            Services.Register<IStationOxygen>(_expedition);
            Services.Register<ISyncedStationOxygen>(_expedition);
        }

        public void Uninstall()
        {
            Services.Unregister<ISyncedStationOxygen>();
            Services.Unregister<IStationOxygen>();
            Services.Unregister<ITripMirror>();
            Services.Unregister<IExpedition>();
            Services.Unregister<RoundDoor>();
            if (_expedition == null)
            {
                return;
            }
            // Uninstall may run in any order at shutdown.
            Find<ISimulation>()?.Remove(_expedition);
            Find<IInteractions>()?.RemoveProvider(_waysHome);
            _section.Dispose();
            _section = null;
            _expedition.Dispose();
            _expedition = null;
            _waysHome = null;
        }

        private static T Find<T>() where T : class
        {
            return Services.TryGet<T>(out var service) ? service : null;
        }
    }
}
