using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Story;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>Registers IFlyers, IFlyerRegistry, IRescuePods and IWalker, and joins trips and the simulation.</summary>
    [Serializable]
    public sealed class PlayerModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(INetSession), typeof(IRequestChannel), typeof(IContentDatabase), typeof(IContentFiles),
            typeof(ISimulation), typeof(IPlayerCommands), typeof(IInteractions), typeof(IExpedition)
        };

        [Tooltip("Empty = the default feel.")]
        [SerializeField] private PlayerConfig _config;

        [NonSerialized] private RescuePods _pods;
        [NonSerialized] private PodInteractions _podInteractions;
        [NonSerialized] private TripPlayer _tripPlayer;
        [NonSerialized] private Walker _walker;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var content = Services.Get<IContentDatabase>();
            var numbers = new PlayerNumbersReader(content, Services.Get<IContentFiles>().Map(PlayerNumbersReader.MapFile)).Read();
            var settings = _config == null ? new PlayerSettings() : _config.Settings;
            var requests = Services.Get<IRequestChannel>();
            var commands = Services.Get<IPlayerCommands>();
            var interactions = Services.Get<IInteractions>();
            var roster = new FlyerRoster();

            _pods = new RescuePods(roster, requests, Services.Get<INetSession>, numbers);
            _podInteractions = new PodInteractions(_pods, Services.Get<ITripMap>, requests, numbers);
            _walker = new Walker(numbers, interactions, Services.Get<INetSession>, commands);
            _tripPlayer = new TripPlayer(
                roster, _pods, numbers, settings, content.Recoils, commands, interactions, Services.Get<INetSession>,
                new TripServices
                {
                    Map = Services.Get<ITripMap>,
                    Hazards = Services.Get<IHazards>,
                    Equipment = Services.Get<IEquipment>,
                    Story = Services.Get<IStory>
                });

            Services.Register<IFlyers>(roster);
            Services.Register<IFlyerRegistry>(roster);
            Services.Register<IRescuePods>(_pods);
            Services.Register<IWalker>(_walker);
            interactions.AddProvider(_podInteractions);
            Services.Get<IExpedition>().AddParticipant(_tripPlayer);
            var simulation = Services.Get<ISimulation>();
            simulation.Add(_tripPlayer);
            simulation.Add(_walker);
        }

        public void Uninstall()
        {
            // Install may have failed half way, and Services.Reset may already have dropped the others.
            if (_tripPlayer != null)
            {
                if (Services.TryGet<ISimulation>(out var simulation))
                {
                    simulation.Remove(_tripPlayer);
                    simulation.Remove(_walker);
                }
                if (Services.TryGet<IExpedition>(out var expedition))
                {
                    expedition.RemoveParticipant(_tripPlayer);
                }
                if (Services.TryGet<IInteractions>(out var interactions))
                {
                    interactions.RemoveProvider(_podInteractions);
                }
            }
            Services.Unregister<IWalker>();
            Services.Unregister<IRescuePods>();
            Services.Unregister<IFlyerRegistry>();
            Services.Unregister<IFlyers>();
            _walker?.Leave();
            _tripPlayer?.Dispose();
            _pods?.Dispose();
            _walker = null;
            _tripPlayer = null;
            _podInteractions = null;
            _pods = null;
        }
    }
}
