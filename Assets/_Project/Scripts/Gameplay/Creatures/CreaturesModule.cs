using Novent.Gameplay.Shared.Equipment;
using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Events;
using Novent.Core.Save;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Worlds;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Storage;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Registers ICreatures: Driftlife and the boss of a trip.</summary>
    [Serializable]
    public sealed class CreaturesModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(IContentDatabase), typeof(IFlyers), typeof(IStoryAuthority), typeof(INetSession),
            typeof(IRequestChannel), typeof(IEquipment), typeof(ISimulation), typeof(IExpedition), typeof(SaveService), typeof(IStorage)
        };

        [Tooltip("Empty = default settings.")]
        [SerializeField] private CreaturesConfig _config;

        [NonSerialized] private CreatureSystem _system;
        [NonSerialized] private CreatureRequests _requests;
        [NonSerialized] private WorldSection<BossRetrySaveData> _bossRetries;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var settings = _config ? _config.Settings : new CreaturesSettings();
            var expedition = Services.Get<IExpedition>();
            _system = new CreatureSystem(
                Services.Get<IContentDatabase>(),
                Services.Get<IFlyers>(),
                Services.Get<IStoryAuthority>(),
                () => Services.Get<INetSession>(),
                settings,
                BehaviorRegistry.CreateDefault(),
                expedition.IsHome,
                Services.Get<IStorage>());
            _bossRetries = new WorldSection<BossRetrySaveData>(Services.Get<SaveService>(), "bossRetries",
                _system.CaptureBossRetries, _system.RestoreBossRetries);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            _requests = new CreatureRequests(Services.Get<IRequestChannel>(), _system, Services.Get<IEquipment>());
            Services.Get<ISimulation>().Add(_system);
            expedition.AddParticipant(_system);
            Services.Register<ICreatures>(_system);
        }

        private void HandleTripEnded(TripEndedEvent e) => _system.RecordTripOutcome(e.Result.Outcome);

        public void Uninstall()
        {
            Services.Unregister<ICreatures>();
            _requests?.Dispose();
            _requests = null;
            if (_system == null)
            {
                return;
            }
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            _bossRetries.Dispose();
            _bossRetries = null;
            if (Services.TryGet<IExpedition>(out var expedition))
            {
                expedition.RemoveParticipant(_system);
            }
            if (Services.TryGet<ISimulation>(out var simulation))
            {
                simulation.Remove(_system);
            }
            _system = null;
        }
    }
}
