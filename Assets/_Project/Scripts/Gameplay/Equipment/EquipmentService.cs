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
    /// <summary>
    /// Tools and suit levels belong to the crew; which tools and bottles go on the next trip is each
    /// player's own choice.
    /// </summary>
    public sealed class EquipmentService : IEquipmentAuthority, IDisposable
    {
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
        private readonly Dictionary<PlayerId, PlayerKit> _kits = new();
        private readonly List<string> _selectable = new();
        private FlyerStats _stats;
        private bool _isUpgrading;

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

        public IReadOnlyList<string> SelectableTools => _selectable;

        public int MaxBottles => Math.Min(_maxBottlesPerTrip, _storage.Count(GameIds.OxygenBottle));

        public int LevelOf(string targetId)
        {
            return targetId != null && _levels.TryGetValue(targetId, out var level) ? level : 0;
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
            return CheckUpgrade(upgrade, canRefineMissing, out _);
        }

        private Verdict CheckUpgrade(UpgradeDef upgrade, bool canRefineMissing, out MaterialPlan cost)
        {
            cost = null;
            var access = _access.CheckInside();
            if (!access.IsOk)
            {
                return access;
            }
            var level = LevelOf(upgrade.TargetId);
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
                if (blueprint == null && !_story.HasReached(GameIds.MilestoneFirstOrder))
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

        public void Grant(string toolId)
        {
            if (!_content.Equipment.TryGet(toolId, out _) || Owns(toolId))
            {
                return;
            }
            SetLevel(toolId, 1);
            if (_selectable.Contains(toolId))
            {
                foreach (var kit in _kits.Values)
                {
                    kit.PlaceInFreeSlot(toolId);
                }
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
            var data = new EquipmentSaveData();
            foreach (var pair in _levels)
            {
                data.Levels.Add(new EquipmentLevel { TargetId = pair.Key, Level = pair.Value });
            }
            var kit = KitOf(_session().LocalPlayer);
            data.Loadout.AddRange(kit.Slots);
            data.Bottles = kit.ChosenBottles;
            return data;
        }

        /// <param name="data">Null for a new world: the starting tools, no upgrades.</param>
        public void Restore(EquipmentSaveData data)
        {
            _levels.Clear();
            _kits.Clear();
            _selectable.Clear();
            foreach (var tool in _content.Equipment.All)
            {
                if (tool.IsStarting)
                {
                    SetLevel(tool.Id, 1);
                }
            }
            if (data != null)
            {
                foreach (var entry in data.Levels)
                {
                    SetLevel(entry.TargetId, entry.Level);
                }
                RestoreKit(data);
            }
            _stats = _statsTable.Read(LevelOf);
            Announce();
        }

        public void Dispose()
        {
            _requests.Unregister<UpgradeRequest>(HandleUpgrade);
            _requests.Unregister<SetLoadoutRequest>(HandleSetLoadout);
            _requests.Unregister<SetBottlesRequest>(HandleSetBottles);
            EventBus<DevCheatEvent>.Unsubscribe(HandleDevCheat);
        }

        private void RestoreKit(EquipmentSaveData data)
        {
            var kit = new PlayerKit(GameIds.PlasmaTether) { ChosenBottles = data.Bottles };
            for (var i = 1; i < data.Loadout.Count && i < PlayerKit.SlotCount; i++)
            {
                // JsonUtility writes an empty slot as "".
                if (_selectable.Contains(data.Loadout[i]))
                {
                    kit.Place(i, data.Loadout[i]);
                }
            }
            _kits[_session().LocalPlayer] = kit;
        }

        private PlayerKit KitOf(PlayerId player)
        {
            if (!_kits.TryGetValue(player, out var kit))
            {
                kit = new PlayerKit(GameIds.PlasmaTether);
                foreach (var tool in _content.Equipment.All)
                {
                    if (tool.IsStarting && _selectable.Contains(tool.Id))
                    {
                        kit.PlaceInFreeSlot(tool.Id);
                    }
                }
                foreach (var toolId in _selectable)
                {
                    kit.PlaceInFreeSlot(toolId);
                }
                _kits.Add(player, kit);
            }
            return kit;
        }

        private void SetLevel(string targetId, int level)
        {
            _levels[targetId] = level;
            if (level > 0 && targetId != GameIds.PlasmaTether && !_selectable.Contains(targetId)
                && _content.Equipment.TryGet(targetId, out var tool) && !tool.IsKey)
            {
                _selectable.Add(targetId);
                _selectable.Sort(string.CompareOrdinal);
            }
        }

        private void HandleUpgrade(PlayerId sender, UpgradeRequest request)
        {
            if (!_session().IsHost || _isUpgrading || request.UpgradeId == null
                || !_content.Upgrades.TryGet(request.UpgradeId, out var upgrade)
                || !CheckUpgrade(upgrade, request.CanRefineMissing, out var cost).IsOk)
            {
                return;
            }

            // Storage change listeners run synchronously, before this level has been applied.
            _isUpgrading = true;
            try
            {
                if (!_storage.TryTake(cost.Taken, upgrade.Price))
                {
                    return;
                }
                var buyerKit = upgrade.IsToolPurchase ? KitOf(sender) : null;
                SetLevel(upgrade.TargetId, upgrade.ToLevel);
                if (buyerKit != null && _selectable.Contains(upgrade.TargetId))
                {
                    buyerKit.PlaceInFreeSlot(upgrade.TargetId);
                }
                _stats = _statsTable.Read(LevelOf);
                Announce();
                if (!upgrade.IsToolPurchase)
                {
                    EventBus<EquipmentUpgradedEvent>.Publish(new EquipmentUpgradedEvent());
                }
                SaveSoon();
            }
            finally
            {
                _isUpgrading = false;
            }
        }

        private void HandleSetLoadout(PlayerId sender, SetLoadoutRequest request)
        {
            var toolId = string.IsNullOrEmpty(request.ToolId) ? null : request.ToolId;
            if (request.Slot <= 0 || request.Slot >= PlayerKit.SlotCount || !_access.CheckInside().IsOk
                || (toolId != null && !_selectable.Contains(toolId)))
            {
                return;
            }
            KitOf(sender).Place(request.Slot, toolId);
            Announce();
            SaveSoon();
        }

        private void HandleSetBottles(PlayerId sender, SetBottlesRequest request)
        {
            if (request.Count < 0 || request.Count > MaxBottles || !_access.CheckInside().IsOk)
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
