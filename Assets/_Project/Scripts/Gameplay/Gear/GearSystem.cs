using System.IO;
using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Gear.Cargo;
using Novent.Gameplay.Gear.Tools;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using UnityEngine;

namespace Novent.Gameplay.Gear
{
    /// <summary>
    /// Gear on a trip: the local player's belt, everyone's Cargo and the drops. Steps before creatures and
    /// the flyer, so it works with where the flyer ended the step before.
    /// </summary>
    public sealed class GearSystem : IGearAuthority, ISimulationSystem, ITripParticipant, IDisposable, ITripSynced
    {
        private const string CrewScalingTable = "CombatScalingProfile";
        private const string ResistanceField = "CaptureResistanceScale";

        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;
        private readonly IEquipment _equipment;
        private readonly IPlayerCommands _commands;
        private readonly Func<INetSession> _session;
        private readonly Func<IFlyers> _flyersSource;
        private readonly Func<ICreatures> _creaturesSource;
        private readonly ToolRegistry _registry = new();
        private readonly LootDesk _loot;
        private readonly Func<Vector2, bool> _isOnScreen;
        private readonly Func<MapScene, Vector2?> _practiceSpot;
        private IFlyers _flyers;
        private Toolbelt _belt;
        private PlayerId _owner;

        /// <param name="flyers">Read when a trip begins: that module may be installed after this one.</param>
        /// <param name="creatures">Read when a trip begins, for the same reason.</param>
        /// <param name="isOnScreen">Whether the local player's picture shows a point; null = everything is seen.</param>
        public GearSystem(
            IContentDatabase content,
            IRequestChannel requests,
            IEquipment equipment,
            IPlayerCommands commands,
            Func<INetSession> session,
            Func<IFlyers> flyers,
            Func<ICreatures> creatures,
            GearSettings settings,
            Func<Vector2, bool> isOnScreen = null,
            Func<MapScene, Vector2?> practiceSpot = null)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            _commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _flyersSource = flyers ?? throw new ArgumentNullException(nameof(flyers));
            _creaturesSource = creatures ?? throw new ArgumentNullException(nameof(creatures));
            _isOnScreen = isOnScreen;
            _practiceSpot = practiceSpot;
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _loot = new LootDesk(content, requests, equipment, session, settings);
            EventBus<PlayerHitEvent>.Subscribe(HandlePlayerHit);
            EventBus<EquipmentChangedEvent>.Subscribe(HandleEquipmentChanged);
        }

        public GearSettings Settings { get; }

        public string SyncKey => _loot.SyncKey;

        public void WriteSync(BinaryWriter writer) => _loot.WriteSync(writer);

        public void ReadSync(BinaryReader reader) => _loot.ReadSync(reader);
        public ICargo Cargo => _belt != null ? _loot.HoldOf(_owner) : null;
        public IToolbelt Belt => _belt;
        public IReadOnlyList<GroundDrop> Drops => _loot.Drops;

        /// <summary>The space the crew is in; null between trips.</summary>
        public MapScene Scene { get; private set; }

        /// <summary>Null between trips.</summary>
        public ICreatures Creatures { get; private set; }

        public bool IsRunning => Scene != null;

        int ISimulationSystem.Order => SimulationOrder.Gear;
        int ITripParticipant.Order => SimulationOrder.Gear;

        public void Dispose()
        {
            EventBus<PlayerHitEvent>.Unsubscribe(HandlePlayerHit);
            EventBus<EquipmentChangedEvent>.Unsubscribe(HandleEquipmentChanged);
            _loot.Dispose();
        }

        public ICargo CargoOf(PlayerId player)
        {
            return _loot.HoldOf(player);
        }

        /// <summary>Whether the belt can open a container; Ok when it needs no tool.</summary>
        public Verdict CheckContainer(MapNode container)
        {
            return _belt.CheckContainer(container);
        }

        public void BeginTrip(TripContext trip)
        {
            var session = _session();
            _owner = session.LocalPlayer;
            _flyers = _flyersSource();
            Creatures = _creaturesSource();
            _loot.BeginTrip(_flyers);
            var context = new ToolContext(
                _owner, _content, _requests, Creatures, _equipment, Settings,
                ReadResistanceScale(trip.DepartureCrewCount), _isOnScreen);
            _belt = new Toolbelt(context, _registry, _equipment.LoadoutOf(_owner));
        }

        public void EnterScene(MapScene scene)
        {
            Scene = scene;
            _belt.EnterScene(scene, _practiceSpot?.Invoke(scene));
            _loot.EnterScene(scene);
        }

        public void EndTrip()
        {
            _belt?.Release();
            _belt = null;
            _flyers = null;
            Creatures = null;
            Scene = null;
            _loot.EndTrip();
        }

        public void Step(float deltaTime)
        {
            var flyer = _flyers.Local;
            if (flyer != null)
            {
                _belt.Step(flyer, _commands.Current, deltaTime);
            }
            _loot.Step(deltaTime);
        }

        private void HandlePlayerHit(PlayerHitEvent e)
        {
            if (_belt != null && e.Player == _owner)
            {
                _belt.HandleHit(e.Hit);
            }
        }

        private void HandleEquipmentChanged(EquipmentChangedEvent e)
        {
            _belt?.SetLoadout(_equipment.LoadoutOf(_owner));
        }

        // Only the crew sizes the design covers have a row; a bigger crew uses the largest one there is.
        private float ReadResistanceScale(int crewSize)
        {
            for (var size = crewSize; size > 1; size--)
            {
                if (_content.TryNumber(CrewScalingTable, $"regular_{size}p", ResistanceField, out var scale))
                {
                    return scale;
                }
            }
            return 1f;
        }
    }
}
