using System;
using System.IO;
using Novent.Core.Requests;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Player
{
    /// <summary>Gives the local player a flyer for each trip and steps it, then the pods behind the flyers.</summary>
    public sealed class TripPlayer : ITripParticipant, ISimulationSystem, IDisposable, ITripSynced
    {
        private readonly FlyerRoster _roster;
        private readonly RescuePods _pods;
        private readonly PlayerNumbers _numbers;
        private readonly PlayerSettings _settings;
        private readonly IContentTable<RecoilDef> _recoils;
        private readonly IPlayerCommands _commands;
        private readonly IInteractions _interactions;
        private readonly Func<INetSession> _session;
        private readonly TripServices _services;

        private readonly IExpedition _expedition;
        private readonly IRequestChannel _requests;
        private LocalFlyer _flyer;
        private PlayerId? _shareTarget;

        public TripPlayer(
            FlyerRoster roster,
            RescuePods pods,
            PlayerNumbers numbers,
            PlayerSettings settings,
            IContentTable<RecoilDef> recoils,
            IPlayerCommands commands,
            IInteractions interactions,
            Func<INetSession> session,
            TripServices services, IExpedition expedition = null, IRequestChannel requests = null)
        {
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _pods = pods ?? throw new ArgumentNullException(nameof(pods));
            _numbers = numbers ?? throw new ArgumentNullException(nameof(numbers));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _recoils = recoils ?? throw new ArgumentNullException(nameof(recoils));
            _commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _interactions = interactions ?? throw new ArgumentNullException(nameof(interactions));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _services = services ?? throw new ArgumentNullException(nameof(services));
            _expedition = expedition;
            _requests = requests;
            EventBus<ToolFiredEvent>.Subscribe(HandleToolFired);
            EventBus<CacheUsedEvent>.Subscribe(HandleCacheUsed);
            EventBus<DevCheatEvent>.Subscribe(HandleDevCheat);
        }

        public int Order => SimulationOrder.Player;

        public bool IsRunning => _flyer != null;

        public void Dispose()
        {
            EventBus<ToolFiredEvent>.Unsubscribe(HandleToolFired);
            EventBus<CacheUsedEvent>.Unsubscribe(HandleCacheUsed);
            EventBus<DevCheatEvent>.Unsubscribe(HandleDevCheat);
            EndTrip();
        }

        public void BeginTrip(TripContext trip)
        {
            EndTrip();
            var player = _session().LocalPlayer;
            var map = _services.Map();
            _pods.BeginTrip(map, _services.Story(), _expedition?.IsCrewTrip == true);
            _flyer = new LocalFlyer(
                player,
                _services.Equipment().StatsOf(player),
                _numbers,
                _settings,
                new FlyerWorld(_commands, _interactions, map, _services.Hazards(), _pods),
                _expedition?.IsCrewTrip == true, !_session().IsHost && _expedition?.IsCrewTrip == true);
            _roster.SetLocal(_flyer);
            _interactions.SetActor(_flyer);
        }

        public string SyncKey => "pods";

        public void WriteSync(BinaryWriter writer) => _pods.WriteSync(writer);

        public void ReadSync(BinaryReader reader) => _pods.ReadSync(reader);

        public void EnterScene(MapScene scene)
        {
            _pods.EnterScene();
            _flyer.Enter(scene.Geometry, scene.Spawn, scene.SpawnFacingDegrees);
        }

        public void EndTrip()
        {
            if (_flyer == null)
            {
                return;
            }
            if (ReferenceEquals(_interactions.Actor, _flyer))
            {
                _interactions.SetActor(null);
            }
            _flyer = null;
            _shareTarget = null;
            _roster.Clear();
            _pods.EndTrip();
        }

        public void Step(float deltaTime)
        {
            // Running out of Oxy may end the trip inside this call.
            _flyer.Step(deltaTime);
            _pods.Step();
            if (_flyer != null && _expedition?.IsCrewTrip == true)
            {
                StepShare();
            }
        }

        private void StepShare()
        {
            var target = _commands.Current.ShareHeld ? _expedition.ShareTarget(_flyer) : null;
            if (_shareTarget == target)
            {
                return;
            }
            _shareTarget = target;
            _requests.Send(new ShareOxygenRequest
            {
                TripIndex = _expedition.Current.TripIndex,
                IsHeld = target.HasValue,
                Recipient = target?.Value ?? 0UL
            });
        }

        private void HandleToolFired(ToolFiredEvent e)
        {
            if (IsLocal(e.Player) && _recoils.TryGet(e.ToolId, out var recoil))
            {
                _flyer.Recoil(recoil, e.Direction);
            }
        }

        private void HandleCacheUsed(CacheUsedEvent e)
        {
            if (IsLocal(e.Player))
            {
                _flyer.RestoreFromCache(e.Amount);
            }
        }

        private void HandleDevCheat(DevCheatEvent e)
        {
            if (!IsLocal(e.Player))
            {
                return;
            }
            switch (e.Request.Cheat)
            {
                case DevCheat.Teleport:
                    _flyer.Teleport(e.Request.Position.ToPlane());
                    break;
                case DevCheat.ToggleInfiniteOxygen:
                    _flyer.ToggleInfiniteOxygen();
                    break;
            }
        }

        private bool IsLocal(PlayerId player)
        {
            return _flyer != null && _flyer.Owner == player;
        }
    }
}
