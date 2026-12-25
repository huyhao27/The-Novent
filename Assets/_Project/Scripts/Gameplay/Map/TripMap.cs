using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Map.Scenes;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using UnityEngine;

namespace Novent.Gameplay.Map
{
    /// <summary>
    /// The running trip's belt and Cinder, both built at the start, and what changed in them since. Every machine
    /// builds the same map; the changing methods are for the host's request handlers.
    /// </summary>
    public sealed class TripMap : ITripMap, ITripParticipant, ISimulationSystem, IDisposable
    {
        private readonly MapBuilder _builder;
        private readonly IStorage _storage;
        private readonly IStory _story;
        private readonly IStation _station;
        private readonly Func<IFlyers> _flyers;
        private readonly CinderDoors _doors;
        private readonly RimCurrent _rim;
        private readonly Dictionary<string, MapNode> _nodes = new();

        private MapScene _belt;
        private MapScene _cinder;
        private uint _seed;
        private int _usedCaches;
        private MapSolid _slidingDoor;
        private float _slideSeconds;

        public TripMap(
            MapBuilder builder,
            IStorage storage,
            IEquipment equipment,
            IStory story,
            IStation station,
            Func<IFlyers> flyers,
            float stepSeconds)
        {
            _builder = builder ?? throw new ArgumentNullException(nameof(builder));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _story = story ?? throw new ArgumentNullException(nameof(story));
            _station = station ?? throw new ArgumentNullException(nameof(station));
            _flyers = flyers ?? throw new ArgumentNullException(nameof(flyers));
            _doors = new CinderDoors(equipment, story);
            _rim = new RimCurrent(builder.Rim, builder.Shore, stepSeconds);
            EventBus<BossDefeatedEvent>.Subscribe(HandleBossDefeated);
        }

        public MapScene Current { get; private set; }

        public int Order => SimulationOrder.Map;

        public bool IsRunning => Current != null;

        public float RimInputFactor => IsInBelt && _rim.IsGripping ? (float)_builder.Rim.InputFactor : 1f;

        /// <summary>Reach for a cache, u.</summary>
        public float PickupRadius => _builder.PickupRadius;

        public PowerSocketRules Sockets => _builder.Sockets;

        /// <summary>False once the crew used as many caches as a trip allows.</summary>
        public bool HasCacheUsesLeft => _usedCaches < _builder.CacheUseLimit;

        private bool IsInBelt => Current != null && Current == _belt;

        public void Dispose()
        {
            EventBus<BossDefeatedEvent>.Unsubscribe(HandleBossDefeated);
        }

        public void BeginTrip(TripContext trip)
        {
            _seed = trip.Seed;
            _usedCaches = 0;
            _belt = _builder.BuildBelt(_seed, trip.Phase);
            _cinder = _builder.BuildCinder(_seed, IsHome);
            _slidingDoor = null;
            _nodes.Clear();
            Index(_belt.Nodes);
            Index(_cinder.Nodes);
            if (_story.HasFlag(StoryFlags.BossDefeated))
            {
                AddToCinder(_builder.BuildLeftBossLoot(_seed, IsHome));
            }

            Current = _belt;
            _rim.Reset();
        }

        public void EnterScene(MapScene scene)
        {
            _rim.Reset();
        }

        public void EndTrip()
        {
            Current = null;
            _belt = null;
            _cinder = null;
            _slidingDoor = null;
            _nodes.Clear();
            _rim.Reset();
        }

        public bool TryGetScene(string sceneId, out MapScene scene)
        {
            scene = sceneId == SceneIds.Belt ? _belt : sceneId == SceneIds.Cinder ? _cinder : null;
            return scene != null;
        }

        public bool TryFindNode(string nodeId, out MapNode node)
        {
            node = null;
            return nodeId != null && _nodes.TryGetValue(nodeId, out node);
        }

        public Verdict CheckPortal(string portalId)
        {
            return portalId != MapBuilder.EnterPortalId || _station.IsWorking(GameIds.RoomMooring)
                ? Verdict.Ok
                : Verdict.No("map.portal.need-mooring");
        }

        public Vector2 RimPush(Vector2 position)
        {
            return IsInBelt ? _rim.Step(position) : Vector2.zero;
        }

        /// <summary>
        /// Slides a powered door and finds beacons near any flyer. Runs on every machine, from the same synced
        /// positions.
        /// </summary>
        public void Step(float deltaTime)
        {
            SlideDoor(deltaTime);
            IFlyers flyers = _flyers();
            if (flyers == null)
            {
                return;
            }

            for (int i = 0; i < Current.Beacons.Count; i++)
            {
                BeaconPoint beacon = Current.Beacons[i];
                if (!beacon.IsKnown && beacon.IsActive && IsAnyoneNear(flyers, beacon.Position))
                {
                    beacon.IsKnown = true;
                    EventBus<BeaconFoundEvent>.Publish(new BeaconFoundEvent(beacon.Id));
                }
            }
        }

        /// <summary>True when the node is in the space the crew is in and still there to take.</summary>
        public bool TryFindHere(string nodeId, out MapNode node)
        {
            if (!TryFindNode(nodeId, out node) || node.IsDone)
            {
                return false;
            }

            for (int i = 0; i < Current.Nodes.Count; i++)
            {
                if (Current.Nodes[i] == node)
                {
                    return true;
                }
            }

            return false;
        }

        public void Take(PlayerId player, MapNode node)
        {
            node.IsDone = true;
            EventBus<NodeTakenEvent>.Publish(new NodeTakenEvent(player, node));
        }

        public void UseCache(PlayerId player, OxygenCachePoint cache)
        {
            cache.IsUsed = true;
            _usedCaches++;
            EventBus<CacheUsedEvent>.Publish(new CacheUsedEvent(player, cache.Id, cache.Amount));
        }

        /// <summary>Opens a door whose condition is met; its beacon lights up with it.</summary>
        public bool TryOpenDoor(string doorId)
        {
            if (_cinder == null || !_doors.CanOpen(doorId))
            {
                return false;
            }

            return Open(doorId);
        }

        /// <summary>The post that opens this door, in the space the crew is in.</summary>
        public bool TryFindSocket(string doorId, out DoorSocket socket)
        {
            socket = null;
            for (int i = 0; Current != null && i < Current.Sockets.Count; i++)
            {
                socket = Current.Sockets[i].DoorId == doorId ? Current.Sockets[i] : socket;
            }

            return socket != null;
        }

        public Verdict CheckSocket(DoorSocket socket)
        {
            return _doors.CanOpen(socket.DoorId) ? Verdict.Ok : Verdict.No("map.socket.need-key");
        }

        /// <summary>Powers the post beside a door; the door slides open a moment later.</summary>
        public void Power(DoorSocket socket)
        {
            MapSolid door = _cinder != null ? DoorOf(socket.DoorId) : null;
            if (door == null || !door.IsBlocking || socket.IsPowered || !CheckSocket(socket).IsOk)
            {
                return;
            }

            socket.IsPowered = true;
            _slidingDoor = door;
            _slideSeconds = 0f;
        }

        /// <summary>Moves the whole crew. Doors the crew earned since stand open when they come in.</summary>
        public void MoveTo(string sceneId)
        {
            if (Current == null || sceneId == Current.Id || !TryGetScene(sceneId, out MapScene target))
            {
                return;
            }

            string from = Current.Id;
            Current = target;
            _rim.Reset();
            if (target == _belt)
            {
                _belt.Spawn = _builder.CinderReturn;
                _belt.SpawnFacingDegrees = _builder.CinderReturnFacingDegrees;
            }
            else
            {
                for (int i = 0; i < _cinder.Doors.Count; i++)
                {
                    if (_doors.IsOpenOnEntry(_cinder.Doors[i].Id))
                    {
                        Open(_cinder.Doors[i].Id);
                    }
                }
            }

            EventBus<TripSceneChangedEvent>.Publish(new TripSceneChangedEvent(from, sceneId));
        }

        private void SlideDoor(float deltaTime)
        {
            if (_slidingDoor == null)
            {
                return;
            }

            _slideSeconds += deltaTime;
            MapSolid door = _slidingDoor;
            float share = Sockets.OpenShare(_slideSeconds);
            if (share >= 0.5f)
            {
                Open(door.Id);
            }

            // Set last: opening counts as fully open, for doors that do not slide.
            door.OpenShare = share;
            if (share >= 1f)
            {
                _slidingDoor = null;
            }
        }

        private MapSolid DoorOf(string doorId)
        {
            for (int i = 0; i < _cinder.Doors.Count; i++)
            {
                if (_cinder.Doors[i].Id == doorId)
                {
                    return _cinder.Doors[i];
                }
            }

            return null;
        }

        private bool Open(string doorId)
        {
            MapSolid door = DoorOf(doorId);
            if (door == null || !door.IsBlocking)
            {
                return false;
            }

            door.IsBlocking = false;
            door.OpenShare = 1f;
            for (int i = 0; i < _cinder.Sockets.Count; i++)
            {
                _cinder.Sockets[i].IsPowered |= _cinder.Sockets[i].DoorId == doorId;
            }

            for (int i = 0; i < _cinder.Beacons.Count; i++)
            {
                _cinder.Beacons[i].IsActive |= _cinder.Beacons[i].RequiredDoorId == doorId;
            }

            EventBus<DoorOpenedEvent>.Publish(new DoorOpenedEvent(doorId));
            return true;
        }

        private void HandleBossDefeated(BossDefeatedEvent e)
        {
            if (_cinder == null)
            {
                return;
            }

            if (!_nodes.ContainsKey(MapBuilder.BossLootNodeId))
            {
                AddToCinder(_builder.BuildBossLoot(_seed, e.Position, IsHome));
            }

            // Not through its condition: the story may set the flag after this handler.
            Open(CinderDoors.BossDoor);
        }

        private bool IsAnyoneNear(IFlyers flyers, Vector2 position)
        {
            float radius = _builder.BeaconDiscoveryRadius;
            for (int i = 0; i < flyers.All.Count; i++)
            {
                if ((flyers.All[i].Position - position).sqrMagnitude <= radius * radius)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsHome(string itemId)
        {
            // The core is used up by the engine, so the story and the engine know about it too.
            return _storage.Count(itemId) > 0
                || (itemId == GameIds.BossCore
                    && (_story.HasFlag(StoryFlags.BossLootHome) || _station.IsWorking(GameIds.RoomEngine)));
        }

        private void AddToCinder(IReadOnlyList<MapNode> nodes)
        {
            var all = new List<MapNode>(_cinder.Nodes);
            all.AddRange(nodes);
            _cinder.Nodes = all;
            Index(nodes);
        }

        private void Index(IReadOnlyList<MapNode> nodes)
        {
            foreach (MapNode node in nodes)
            {
                _nodes.Add(node.Id, node);
            }
        }
    }
}
