using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.Equipment
{
    /// <summary>Suit upgrades and station keys belong to the crew. Weapons and tools belong to each player.</summary>
    public sealed class EquipmentService : IEquipmentAuthority, IDisposable
    {
        private const string HostKit = "";

        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;
        private readonly IStorageAuthority _storage;
        private readonly IMaterialPlanner _planner;
        private readonly IStation _station;
        private readonly IStationAccess _access;
        private readonly IStory _story;
        private readonly FlyerStatsTable _statsTable;
        private readonly Func<INetSession> _session;
        private readonly int _maxBottlesPerTrip;

        private readonly Dictionary<string, int> _levels = new();
        private readonly Dictionary<string, PlayerKit> _kits = new();
        private readonly Dictionary<PlayerId, string> _profileKeys = new();
        private readonly Dictionary<PlayerId, PlayerKit> _remoteKits = new();
        private FlyerStats _stats;
        private bool _canBuyTools;

        public EquipmentService(
            IContentDatabase content,
            IRequestChannel requests,
            IStorageAuthority storage,
            IMaterialPlanner planner,
            IStation station,
            IStationAccess access,
            IStory story,
            FlyerStatsTable statsTable,
            Func<INetSession> session)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _planner = planner ?? throw new ArgumentNullException(nameof(planner));
            _station = station ?? throw new ArgumentNullException(nameof(station));
            _access = access ?? throw new ArgumentNullException(nameof(access));
            _story = story ?? throw new ArgumentNullException(nameof(story));
            _statsTable = statsTable ?? throw new ArgumentNullException(nameof(statsTable));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _maxBottlesPerTrip = (int)content.Number("OxygenConsumable", GameIds.OxygenBottle, "MaxCarryPerTrip");
            Restore(null);

            _requests.Register<UpgradeRequest>(HandleUpgrade);
            _requests.Register<SetLoadoutRequest>(HandleSetLoadout);
            _requests.Register<SetBottlesRequest>(HandleSetBottles);
            EventBus<DevCheatEvent>.Subscribe(HandleDevCheat);
        }

        public IReadOnlyList<string> SelectableTools => KitOf(_session().LocalPlayer).Selectable;

        public int MaxBottles => Math.Min(_maxBottlesPerTrip, _storage.Count(GameIds.OxygenBottle));

        public int LevelOf(string targetId)
        {
            return LevelOf(_session().LocalPlayer, targetId);
        }

        public int LevelOf(PlayerId player, string targetId)
        {
            if (targetId == null)
            {
                return 0;
            }
            return LevelOf(KitOf(player), targetId);
        }

        private int LevelOf(PlayerKit kit, string targetId)
        {
            var levels = IsPersonal(targetId) ? kit.Levels : _levels;
            return levels.TryGetValue(targetId, out var level) ? level : 0;
        }

        public bool Owns(string toolId)
        {
            return LevelOf(toolId) > 0;
        }

        public IReadOnlyList<string> LoadoutOf(PlayerId player)
        {
            return KitOf(player).Slots;
        }

        public int BottlesOf(PlayerId player)
        {
            var kit = KitOf(player);
            // Clamped when read: bottles may have been used up by something else since the choice.
            return kit.PackedBottles ?? Math.Min(kit.ChosenBottles, MaxBottles);
        }

        public FlyerStats StatsOf(PlayerId player)
        {
            return _stats;
        }

        public Verdict CheckUpgrade(string upgradeId, bool canRefineMissing = false)
        {
            if (upgradeId == null || !_content.Upgrades.TryGet(upgradeId, out var upgrade))
            {
                return Verdict.No("equipment.not-owned");
            }
            return CheckUpgrade(_session().LocalPlayer, upgrade, canRefineMissing, out _, false);
        }

        private Verdict CheckUpgrade(PlayerId player, UpgradeDef upgrade, bool canRefineMissing,
            out MaterialPlan cost, bool checkReach = true)
        {
            cost = null;
            var access = checkReach ? _access.CheckInside(player, GameIds.RoomWorkshop) : _access.CheckInside();
            if (!access.IsOk)
            {
                return access;
            }
            var level = LevelOf(player, upgrade.TargetId);
            if (level >= upgrade.ToLevel)
            {
                return Verdict.No("equipment.already-upgraded");
            }
            if (level != upgrade.FromLevel)
            {
                return Verdict.No("equipment.not-owned");
            }
            if (!_station.IsWorking(GameIds.RoomWorkshop))
            {
                return Verdict.No("workshop.broken");
            }
            if (upgrade.IsToolPurchase)
            {
                var blueprint = _content.Equipment.Get(upgrade.TargetId).BlueprintId;
                if (blueprint != null && _storage.Count(blueprint) == 0)
                {
                    return Verdict.No("workshop.need-blueprint");
                }
                if (blueprint == null && !CanBuyTools)
                {
                    return Verdict.No("equipment.after-first-sale");
                }
            }
            if (_storage.Tally < upgrade.Price)
            {
                return Verdict.No("storage.need-tally", upgrade.Price);
            }
            cost = _planner.Plan(_content.Recipes.Get(upgrade.CostRecipeId).Inputs, 1, canRefineMissing);
            return cost.IsAffordable ? Verdict.Ok : Verdict.No("storage.not-enough");
        }

        private bool CanBuyTools => _session().IsHost ? _story.HasReached(GameIds.MilestoneFirstOrder) : _canBuyTools;

        public void Grant(string toolId) => Grant(_session().LocalPlayer, toolId);

        public void Grant(PlayerId player, string toolId) => Grant(KitOf(player), toolId);

        public void GrantForProfile(string profile, string toolId)
        {
            var session = _session();
            var local = session.LocalPlayer;
            var localProfile = (session as IPlayerProfiles)?.ProfileOf(local) ?? local.ToString();
            Grant(KitForKey(profile == localProfile ? HostKit : profile), toolId);
        }

        private void Grant(PlayerKit kit, string toolId)
        {
            if (!_content.Equipment.TryGet(toolId, out _) || LevelOf(kit, toolId) > 0)
            {
                return;
            }
            SetLevel(kit, toolId, 1);
            if (kit.Selectable.Contains(toolId))
            {
                kit.PlaceInFreeSlot(toolId);
            }
            Announce();
        }

        public void PackBottles(PlayerId player)
        {
            var kit = KitOf(player);
            var count = BottlesOf(player);
            kit.PackedBottles = count > 0 && _storage.TryTake(new[] { new ItemAmount(GameIds.OxygenBottle, count) })
                ? count
                : 0;
            Announce();
        }

        public void UnpackBottles(PlayerId player, int left)
        {
            var kit = KitOf(player);
            if (kit.PackedBottles == null)
            {
                return;
            }
            var returned = Math.Min(left, kit.PackedBottles.Value);
            kit.PackedBottles = null;
            _storage.Add(GameIds.OxygenBottle, returned);
            Announce();
        }

        public EquipmentSaveData Capture()
        {
            var host = CaptureKit(KitOf(_session().LocalPlayer));
            var data = new EquipmentSaveData { Loadout = host.Loadout, Bottles = host.Bottles };
            WriteLevels(_levels, data.Levels);
            data.Levels.AddRange(host.Levels);
            foreach (var pair in _kits)
            {
                if (pair.Key != HostKit)
                {
                    var kit = CaptureKit(pair.Value);
                    kit.Profile = pair.Key;
                    kit.PackedBottles = -1;
                    data.GuestKits.Add(kit);
                }
            }
            return data;
        }

        public void Restore(EquipmentSaveData data)
        {
            ResetLevels();
            if (data != null)
            {
                _kits[HostKit] = RestoreKit(new PlayerKitSaveData
                {
                    Levels = data.Levels, Loadout = data.Loadout, Bottles = data.Bottles
                });
                foreach (var kit in data.GuestKits ?? new List<PlayerKitSaveData>())
                {
                    if (!string.IsNullOrEmpty(kit.Profile))
                    {
                        _kits[kit.Profile] = RestoreKit(kit);
                    }
                }
            }
            UpdateStats();
            Announce();
        }

        public EquipmentSnapshot CaptureSnapshot()
        {
            var snapshot = new EquipmentSnapshot { CanBuyTools = CanBuyTools };
            WriteLevels(_levels, snapshot.SharedLevels);
            var session = _session();
            var players = (session as IPlayerProfiles)?.ApprovedPlayers ?? session.Players;
            foreach (var player in players)
            {
                var kit = CaptureKit(KitOf(player));
                kit.Player = player.Value;
                snapshot.Kits.Add(kit);
            }
            return snapshot;
        }

        public void ApplySnapshot(EquipmentSnapshot snapshot)
        {
            ResetLevels();
            _canBuyTools = snapshot?.CanBuyTools ?? false;
            if (snapshot != null)
            {
                foreach (var level in snapshot.SharedLevels)
                {
                    _levels[level.TargetId] = level.Level;
                }
                foreach (var kit in snapshot.Kits)
                {
                    _remoteKits[new PlayerId(kit.Player)] = RestoreKit(kit);
                }
            }
            UpdateStats();
            Announce();
        }

        private void ResetLevels()
        {
            _levels.Clear();
            _kits.Clear();
            _profileKeys.Clear();
            _remoteKits.Clear();
            foreach (var tool in _content.Equipment.All)
            {
                if (tool.IsStarting && tool.IsKey)
                {
                    _levels[tool.Id] = 1;
                }
            }
        }

        private void UpdateStats()
        {
            _stats = _statsTable.Read(id => _levels.TryGetValue(id, out var level) ? level : 0);
        }

        public void Dispose()
        {
            _requests.Unregister<UpgradeRequest>(HandleUpgrade);
            _requests.Unregister<SetLoadoutRequest>(HandleSetLoadout);
            _requests.Unregister<SetBottlesRequest>(HandleSetBottles);
            EventBus<DevCheatEvent>.Unsubscribe(HandleDevCheat);
        }

        private static PlayerKitSaveData CaptureKit(PlayerKit kit)
        {
            var data = new PlayerKitSaveData { Bottles = kit.ChosenBottles, PackedBottles = kit.PackedBottles ?? -1 };
            data.Loadout.AddRange(kit.Slots);
            WriteLevels(kit.Levels, data.Levels);
            return data;
        }

        private static void WriteLevels(Dictionary<string, int> levels, List<EquipmentLevel> destination)
        {
            foreach (var pair in levels)
            {
                destination.Add(new EquipmentLevel { TargetId = pair.Key, Level = pair.Value });
            }
        }

        private PlayerKit RestoreKit(PlayerKitSaveData data)
        {
            var kit = CreateKit(false);
            kit.ChosenBottles = data.Bottles;
            kit.PackedBottles = data.PackedBottles < 0 ? null : data.PackedBottles;
            foreach (var entry in data.Levels)
            {
                SetLevel(kit, entry.TargetId, entry.Level);
            }
            for (var i = 1; i < data.Loadout.Count && i < PlayerKit.SlotCount; i++)
            {
                if (kit.Selectable.Contains(data.Loadout[i]))
                {
                    kit.Place(i, data.Loadout[i]);
                }
            }
            return kit;
        }

        private PlayerKit CreateKit(bool fillSlots)
        {
            var kit = new PlayerKit(GameIds.PlasmaTether);
            foreach (var tool in _content.Equipment.All)
            {
                if (tool.IsStarting && !tool.IsKey)
                {
                    SetLevel(kit, tool.Id, 1);
                    if (fillSlots && kit.Selectable.Contains(tool.Id))
                    {
                        kit.PlaceInFreeSlot(tool.Id);
                    }
                }
            }
            return kit;
        }

        private PlayerKit KitOf(PlayerId player)
        {
            var session = _session();
            if (!session.IsHost)
            {
                if (!_remoteKits.TryGetValue(player, out var remote))
                {
                    _remoteKits[player] = remote = CreateKit(true);
                }
                return remote;
            }
            // SeatBook assigns returning profiles the same identity even when their connection changes.
            if (!_profileKeys.TryGetValue(player, out var key))
            {
                key = player == session.LocalPlayer ? HostKit
                    : session is IPlayerProfiles profiles ? profiles.ProfileOf(player) : player.ToString();
                _profileKeys[player] = key;
            }
            return KitForKey(key);
        }

        private PlayerKit KitForKey(string key)
        {
            if (!_kits.TryGetValue(key, out var kit))
            {
                _kits[key] = kit = CreateKit(true);
            }
            return kit;
        }

        private bool IsPersonal(string targetId)
        {
            return _content.Equipment.TryGet(targetId, out var tool) && !tool.IsKey;
        }

        private void SetLevel(PlayerKit kit, string targetId, int level)
        {
            if (!IsPersonal(targetId))
            {
                _levels[targetId] = level;
                return;
            }
            kit.Levels[targetId] = level;
            if (level > 0 && targetId != GameIds.PlasmaTether && !kit.Selectable.Contains(targetId))
            {
                kit.Selectable.Add(targetId);
                kit.Selectable.Sort(string.CompareOrdinal);
            }
        }

        private void HandleUpgrade(PlayerId sender, UpgradeRequest request)
        {
            if (!_session().IsHost)
            {
                return;
            }
            var requested = request.UpgradeId != null && _content.Upgrades.TryGet(request.UpgradeId, out var upgrade)
                ? upgrade : null;
            MaterialPlan cost = null;
            var verdict = requested == null ? Verdict.No("equipment.not-owned")
                : CheckUpgrade(sender, requested, request.CanRefineMissing, out cost);
            if (!StationDenial.IsAllowed(sender, verdict))
            {
                return;
            }
            var kit = KitOf(sender);
            if (!_storage.TryExchange(cost.Taken, requested.Price, commit: () =>
            {
                SetLevel(kit, requested.TargetId, requested.ToLevel);
                if (requested.IsToolPurchase && kit.Selectable.Contains(requested.TargetId))
                {
                    kit.PlaceInFreeSlot(requested.TargetId);
                }
                UpdateStats();
            }))
            {
                StationDenial.IsAllowed(sender, Verdict.No("storage.not-enough"));
                return;
            }
            Announce();
            if (!requested.IsToolPurchase)
            {
                EventBus<EquipmentUpgradedEvent>.Publish(new EquipmentUpgradedEvent());
            }
            SaveSoon();
        }

        private void HandleSetLoadout(PlayerId sender, SetLoadoutRequest request)
        {
            var toolId = string.IsNullOrEmpty(request.ToolId) ? null : request.ToolId;
            var kit = KitOf(sender);
            if (request.Slot <= 0 || request.Slot >= PlayerKit.SlotCount
                || !StationDenial.IsAllowed(sender, _access.CheckInside(sender, StationRooms.Airlock))
                || !StationDenial.IsAllowed(sender, toolId == null || kit.Selectable.Contains(toolId)
                    ? Verdict.Ok : Verdict.No("equipment.not-owned")))
            {
                return;
            }
            kit.Place(request.Slot, toolId);
            Announce();
            SaveSoon();
        }

        private void HandleSetBottles(PlayerId sender, SetBottlesRequest request)
        {
            if (request.Count < 0 || request.Count > MaxBottles || !StationDenial.IsAllowed(sender, _access.CheckInside(sender, StationRooms.Airlock)))
            {
                return;
            }
            KitOf(sender).ChosenBottles = request.Count;
            Announce();
            SaveSoon();
        }

        private void HandleDevCheat(DevCheatEvent e)
        {
            if (e.Request.Cheat == DevCheat.AddItem && !string.IsNullOrEmpty(e.Request.ItemId))
            {
                Grant(e.Request.ItemId);
            }
        }

        private static void Announce()
        {
            EventBus<EquipmentChangedEvent>.Publish(new EquipmentChangedEvent());
        }

        private static void SaveSoon()
        {
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }
    }
}
