using System;
using System.IO;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Map.Scenes;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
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
    public sealed class TripMap : ITripMap, IMovableMap, ITripSynced, ITripParticipant, ISimulationSystem, IDisposable
    {
        private readonly MapBuilder _builder;
        private readonly IStorage _storage;
        private readonly IStory _story;
        private readonly IStation _station;
        private readonly Func<IFlyers> _flyers;
        private readonly CinderDoors _doors;
        private readonly RimCurrent _rim;
        private readonly Func<TripContext> _nextTrip;
        private MapScene _chart;
        private uint _chartSeed;
        private DayPhase _chartPhase;
        private readonly Dictionary<string, MapNode> _nodes = new();

        private readonly HashSet<string> _seen = new();

        // What is kept, and what becomes kept if the running trip ends at home.
        private MapDaySaveData _day = new();
        private MapDaySaveData _carried;
        private bool _isNight;
        private MapScene _belt;
        private MapScene _cinder;
        private uint _seed;
        private int _usedCaches;
        private MapSolid _slidingDoor;
        private float _slideSeconds;
        // Set only on a client following the host: which map the host built.
        private bool? _hostFirstMap;
        private readonly Dictionary<string, float> _wholeDurability = new();
        private readonly Dictionary<string, PlayerId> _cacheUsers = new();

        public TripMap(
            MapBuilder builder,
            IStorage storage,
            IEquipment equipment,
            IStory story,
            IStation station,
            Func<IFlyers> flyers,
            float stepSeconds,
            Func<TripContext> nextTrip = null)
        {
            _nextTrip = nextTrip;
            _builder = builder ?? throw new ArgumentNullException(nameof(builder));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _story = story ?? throw new ArgumentNullException(nameof(story));
            _station = station ?? throw new ArgumentNullException(nameof(station));
            _flyers = flyers ?? throw new ArgumentNullException(nameof(flyers));
            _doors = new CinderDoors(equipment, story);
            _rim = new RimCurrent(builder.Rim, builder.Shore, stepSeconds);
            EventBus<BossDefeatedEvent>.Subscribe(HandleBossDefeated);
            EventBus<CreatureCapturedEvent>.Subscribe(HandleCreatureCaptured);
            EventBus<CreatureDiedEvent>.Subscribe(HandleCreatureDied);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
        }

        public MapScene Current { get; private set; }

        public MapScene Chart => Current ?? DrawChart();

        public int Order => SimulationOrder.Map;

        public bool IsRunning => Current != null;

        public float RimInputFactor => IsInBelt && _rim.IsGripping ? (float)_builder.Rim.InputFactor : 1f;

        /// <summary>Reach for a cache, u.</summary>
        public float PickupRadius => _builder.PickupRadius;

        public PowerSocketRules Sockets => _builder.Sockets;

        /// <summary>False once the crew used as many caches as a trip allows.</summary>
        public bool HasCacheUsesLeft => _usedCaches < _builder.CacheUseLimit;

        public ISet<string> Seen => _seen;

        private bool IsInBelt => Current != null && Current == _belt;

        // Until the mooring room works the map is the first one, fully stocked, on every trip.
        private bool KeepsDay => _hostFirstMap.HasValue
            ? !_hostFirstMap.Value
            : _station.IsWorking(GameIds.RoomMooring);

        public void FollowHost(bool isFirstMap) => _hostFirstMap = isFirstMap;

        public string SyncKey => "map";

        public MapDaySaveData Capture()
        {
            _day.Generator = MapDaySaveData.CurrentGenerator;
            return _day;
        }

        /// <param name="data">Null for a new world and for a save made before the map was kept.</param>
        public void Restore(MapDaySaveData data)
        {
            _day = data != null && data.Generator == MapDaySaveData.CurrentGenerator ? data : new MapDaySaveData();
            _carried = null;
            _chart = null;
        }

        public void Dispose()
        {
            EventBus<BossDefeatedEvent>.Unsubscribe(HandleBossDefeated);
            EventBus<CreatureCapturedEvent>.Unsubscribe(HandleCreatureCaptured);
            EventBus<CreatureDiedEvent>.Unsubscribe(HandleCreatureDied);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
        }

        // The station's look at the belt: a copy of its own, marked with what the crew brought home today.
        private MapScene DrawChart()
        {
            TripContext next = _nextTrip?.Invoke();
            if (next == null)
            {
                return null;
            }

            if (_chart != null && next.Seed == _chartSeed && next.Phase == _chartPhase)
            {
                return _chart;
            }

            _chartSeed = next.Seed;
            _chartPhase = next.Phase;
            _chart = _builder.BuildBelt(next.Seed, next.Phase);
            if (!KeepsDay)
            {
                _builder.PlaceFirstTripNodes(_chart);
            }

            _seen.Clear();
            if (!KeepsDay || _day.Seed != next.Seed)
            {
                return _chart;
            }

            _seen.UnionWith(_day.Seen);
            var taken = new HashSet<string>(_day.Taken);
            foreach (MapNode node in _chart.Nodes)
            {
                node.IsDone |= taken.Contains(node.Id);
            }

            Mark(_chart, taken);
            return _chart;
        }

        private void Mark(MapScene scene, HashSet<string> taken)
        {
            foreach (OxygenCachePoint cache in scene.Caches)
            {
                cache.IsUsed |= taken.Contains(cache.Id);
            }

            foreach (BeaconPoint beacon in scene.Beacons)
            {
                beacon.IsKnown |= _seen.Contains(beacon.Id);
            }
        }

        public void BeginTrip(TripContext trip)
        {
            _chart = null;
            _seed = trip.Seed;
            _isNight = trip.IsNight;
            _usedCaches = 0;
            _belt = _builder.BuildBelt(_seed, trip.Phase);
            // Until the mooring works every trip is the first one, with the finds that repair it (map.md 2.4.1).
            if (!KeepsDay)
            {
                _builder.PlaceFirstTripNodes(_belt);
            }
            _cinder = _builder.BuildCinder(_seed, IsHome);
            _slidingDoor = null;
            _nodes.Clear();
            Index(_belt.Nodes);
            Index(_cinder.Nodes);
            if (_story.HasFlag(StoryFlags.BossDefeated))
            {
                AddToCinder(_builder.BuildLeftBossLoot(_seed, IsHome));
            }

            ApplyDay();
            Current = _belt;
            _rim.Reset();
        }

        public void EnterScene(MapScene scene)
        {
            _rim.Reset();
        }

        public void EndTrip()
        {
            _chart = null;
            _carried = Current != null && KeepsDay ? Snapshot() : null;
            Current = null;
            _belt = null;
            _cinder = null;
            _slidingDoor = null;
            _nodes.Clear();
            _wholeDurability.Clear();
            _cacheUsers.Clear();
            _hostFirstMap = null;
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
                    _seen.Add(beacon.Id);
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
            _cacheUsers[cache.Id] = player;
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

        private void ApplyDay()
        {
            _carried = null;
            _cacheUsers.Clear();
            _wholeDurability.Clear();
            foreach (MapNode node in _nodes.Values)
            {
                _wholeDurability[node.Id] = node.Durability;
            }

            // A client's own save says nothing about the host's day; the host's state follows.
            if (_hostFirstMap.HasValue || !KeepsDay || _day.Seed != _seed)
            {
                _day = new MapDaySaveData { Seed = _seed };
            }

            _seen.Clear();
            _seen.UnionWith(_day.Seen);
            var taken = new HashSet<string>(_day.Taken);
            foreach (MapNode node in _nodes.Values)
            {
                node.IsDone |= taken.Contains(node.Id);
            }

            foreach (SavedLeftover saved in _day.Leftovers)
            {
                if (_nodes.TryGetValue(saved.NodeId, out MapNode node))
                {
                    node.Leftovers.Add(new NodeLeftover(new ItemAmount(saved.ItemId, saved.Quantity), saved.Position));
                }
            }

            foreach (MapScene scene in new[] { _belt, _cinder })
            {
                Mark(scene, taken);
                foreach (CreatureSite site in scene.Creatures)
                {
                    foreach (SavedLoss loss in _day.Losses)
                    {
                        if (loss.SiteId == site.Id && loss.IsNight == _isNight)
                        {
                            site.Lost = loss.Count;
                        }
                    }
                }
            }
        }

        public void WriteSync(BinaryWriter writer)
        {
            var changed = new List<MapNode>();
            foreach (MapNode node in _nodes.Values)
            {
                if (node.IsDone || !_wholeDurability.TryGetValue(node.Id, out var whole) || node.Durability < whole)
                {
                    changed.Add(node);
                }
            }

            writer.Write(changed.Count);
            foreach (MapNode node in changed)
            {
                writer.Write(node.Id);
                writer.Write(node.IsDone);
                writer.Write(node.Durability);
            }

            var scenes = new[] { _belt, _cinder };
            writer.Write(_seen.Count);
            foreach (var seen in _seen)
            {
                writer.Write(seen);
            }

            foreach (MapScene scene in scenes)
            {
                foreach (OxygenCachePoint cache in scene.Caches)
                {
                    writer.Write(cache.IsUsed);
                    writer.Write(_cacheUsers.TryGetValue(cache.Id, out var user));
                    writer.Write(user.Value);
                }

                foreach (BeaconPoint beacon in scene.Beacons)
                {
                    writer.Write(beacon.IsKnown);
                    writer.Write(beacon.IsActive);
                }
            }

            foreach (MapSolid door in _cinder.Doors)
            {
                writer.Write(door.IsBlocking);
            }

            foreach (DoorSocket socket in _cinder.Sockets)
            {
                writer.Write(socket.IsPowered);
            }
        }

        // Both machines built the same map from the same seed, so lists line up by order.
        public void ReadSync(BinaryReader reader)
        {
            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                var id = reader.ReadString();
                var isDone = reader.ReadBoolean();
                var durability = reader.ReadSingle();
                if (_nodes.TryGetValue(id, out MapNode node))
                {
                    node.IsDone = isDone;
                    node.Durability = durability;
                }
            }

            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                _seen.Add(reader.ReadString());
            }

            foreach (MapScene scene in new[] { _belt, _cinder })
            {
                foreach (OxygenCachePoint cache in scene.Caches)
                {
                    var isUsed = reader.ReadBoolean();
                    var hasUser = reader.ReadBoolean();
                    var user = new PlayerId(reader.ReadUInt64());
                    if (isUsed && !cache.IsUsed)
                    {
                        cache.IsUsed = true;
                        _usedCaches++;
                        // The user's own machine refills their tank.
                        if (hasUser)
                        {
                            EventBus<CacheUsedEvent>.Publish(new CacheUsedEvent(user, cache.Id, cache.Amount));
                        }
                    }
                }

                foreach (BeaconPoint beacon in scene.Beacons)
                {
                    beacon.IsKnown |= reader.ReadBoolean();
                    beacon.IsActive |= reader.ReadBoolean();
                }
            }

            var isBlocking = new bool[_cinder.Doors.Count];
            for (var i = 0; i < isBlocking.Length; i++)
            {
                isBlocking[i] = reader.ReadBoolean();
            }

            foreach (DoorSocket socket in _cinder.Sockets)
            {
                if (reader.ReadBoolean() && !socket.IsPowered)
                {
                    // Slides here too, as on the host.
                    socket.IsPowered = true;
                    _slidingDoor = DoorOf(socket.DoorId);
                    _slideSeconds = 0f;
                }
            }

            for (var i = 0; i < isBlocking.Length; i++)
            {
                if (!isBlocking[i] && _cinder.Doors[i] != _slidingDoor)
                {
                    Open(_cinder.Doors[i].Id);
                }
            }
        }

        private MapDaySaveData Snapshot()
        {
            var day = new MapDaySaveData { Seed = _seed, Seen = new List<string>(_seen) };
            foreach (MapNode node in _nodes.Values)
            {
                // The boss's loot is remembered by the story, not by the day.
                if (!node.IsDone || node.Id == MapBuilder.BossLootNodeId)
                {
                    continue;
                }

                day.Taken.Add(node.Id);
                foreach (NodeLeftover left in node.Leftovers)
                {
                    if (left.Item.Quantity > 0)
                    {
                        day.Leftovers.Add(new SavedLeftover
                        {
                            NodeId = node.Id,
                            ItemId = left.Item.ItemId,
                            Quantity = left.Item.Quantity,
                            Position = left.Position
                        });
                    }
                }
            }

            day.Losses.AddRange(_day.Losses.FindAll(loss => loss.IsNight != _isNight));
            foreach (MapScene scene in new[] { _belt, _cinder })
            {
                foreach (OxygenCachePoint cache in scene.Caches)
                {
                    if (cache.IsUsed)
                    {
                        day.Taken.Add(cache.Id);
                    }
                }

                foreach (CreatureSite site in scene.Creatures)
                {
                    if (site.Lost > 0)
                    {
                        day.Losses.Add(new SavedLoss { SiteId = site.Id, IsNight = _isNight, Count = site.Lost });
                    }
                }
            }

            return day;
        }

        private void HandleCreatureCaptured(CreatureCapturedEvent e)
        {
            CountLost(e.CreatureId);
        }

        private void HandleCreatureDied(CreatureDiedEvent e)
        {
            CountLost(e.CreatureId);
        }

        // A creature's id is its site's id, a colon and its number in the group.
        private void CountLost(string creatureId)
        {
            int cut = creatureId.LastIndexOf(':');
            if (Current == null || cut < 0)
            {
                return;
            }

            string siteId = creatureId.Substring(0, cut);
            foreach (CreatureSite site in Current.Creatures)
            {
                if (site.Id == siteId)
                {
                    site.Lost++;
                }
            }
        }

        private void HandleTripEnded(TripEndedEvent e)
        {
            _chart = null;
            if (e.Result.Outcome == TripOutcome.Returned && _carried != null)
            {
                _day = _carried;
            }

            _carried = null;
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            _chart = null;
            _day = new MapDaySaveData();
            _seen.Clear();
            if (KeepsDay)
            {
                EventBus<NoticePostedEvent>.Publish(
                    new NoticePostedEvent(new TextRef("map.new-day"), NoticeKind.Info));
            }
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
