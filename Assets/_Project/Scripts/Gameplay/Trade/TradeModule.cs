using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Rng;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Worlds;
using UnityEngine;

namespace Novent.Gameplay.Trade
{
    /// <summary>Registers ITrade, the trading hour at the port, and ITradeBoard.</summary>
    [Serializable]
    public sealed class TradeModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(IRequestChannel), typeof(SaveService), typeof(INetSession), typeof(IContentDatabase),
            typeof(ISimulation), typeof(IStorageAuthority), typeof(IStoryAuthority), typeof(IDayCycleAuthority),
            typeof(IStation), typeof(IWalker), typeof(IInteractions), typeof(IPlayerCommands)
        };

        [SerializeField] private TradeConfig _config;

        [NonSerialized] private TradeService _service;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var requests = Services.Get<IRequestChannel>();
            var settings = _config != null ? _config.Settings : new TradeSettings();
            _service = new TradeService(requests, Services.Get<IContentDatabase>(),
                Services.Get<IStorageAuthority>(), Services.Get<IStoryAuthority>(),
                Services.Get<IDayCycleAuthority>(), Services.Get<IStation>(), Services.Get<SaveService>(),
                () => Services.Get<INetSession>(), day => new SeededTradeRandom(StreamOf(day)),
                day => new SeededTradeRandom(StreamOf(day).Fork("services")),
                day => new SeededTradeRandom(StreamOf(day).Fork("nghe")), settings);
            Services.TryGet<IRemoteWalkers>(out var remoteWalkers);
            var controls = new PortControls(_service, Services.Get<IWalker>(), Services.Get<IInteractions>(),
                Services.Get<IPlayerCommands>(), requests, settings, _service.Balance, remoteWalkers);
            _service.Presence = controls;
            // Optional services are looked up when used: they may register after this module.
            _service.SaveWorld = () =>
            {
                if (Services.TryGet(out IWorldLibrary worlds))
                {
                    worlds.SaveCurrent();
                }
            };
            _service.IsAway = () =>
                (Services.TryGet(out IExpedition expedition) && expedition.Current != null)
                || (Services.TryGet(out ISceneFlow flow) && flow.Current == GameScene.MainMenu);
            _service.Equipment = () => Services.TryGet(out IEquipment equipment) ? equipment : null;
            _service.CheckInside = () =>
                Services.TryGet(out IStationAccess access) ? access.CheckInside() : Verdict.Ok;
            _service.IsAtStation = player => !Services.TryGet<IStationAccess>(out var access)
                || access.CheckInside(player).IsOk;
            _service.CanReachBed = player => !Services.TryGet<IStationAccess>(out var access)
                || access.CheckInside(player, StationRooms.CryoPods).IsOk;
            _service.IsPortScene = () => Services.TryGet<ISceneFlow>(out var flow) && flow.Current == GameScene.Port;
            Services.Register<ITrade>(_service);
            Services.Register<ITradePreparation>(_service);
            Services.Register<ISyncedTrade>(_service);
            Services.Register<IVipTrade>(_service);
            Services.Register<ISyncedVipTrade>(_service);
            Services.Register<ITradeBoard>(controls);
            Services.Get<ISimulation>().Add(_service);
        }

        public void Uninstall()
        {
            if (_service == null)
            {
                return;
            }
            if (Services.TryGet(out ISimulation simulation))
            {
                simulation.Remove(_service);
            }
            Services.Unregister<ITradeBoard>();
            Services.Unregister<ISyncedVipTrade>();
            Services.Unregister<IVipTrade>();
            Services.Unregister<ISyncedTrade>();
            Services.Unregister<ITradePreparation>();
            Services.Unregister<ITrade>();
            _service.Dispose();
            _service = null;
        }

        private static SeededRandom StreamOf(int day)
        {
            return new SeededRandom(Services.Get<INetSession>().WorldSeed).Fork("trade:" + day);
        }
    }
}
