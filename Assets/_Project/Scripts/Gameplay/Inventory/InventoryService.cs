using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Inventory;
using UnityEngine;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Owns per-player bags (measured in Khoi) and shared station storage. On the host it executes
    /// IInventoryAuthority mutations, TransferItemRequest transfers, DevCheat.AddItem cheats, and
    /// world save/load of shared storage + suit bag capacity. On clients mutations are rejected and
    /// state arrives through ISyncedInventory from the netcode adapter.
    /// </summary>
    public sealed class InventoryService : IInventoryAuthority, ISyncedInventory, IDisposable
    {
        /// <summary>GDD Player/Upgrade tier 0 bag capacity in Khoi (tiers 0..4: 80, 100, 126, 168, 216).</summary>
        public const int DefaultBagCapacity = 80;

        private readonly IRequestChannel _requests;
        private readonly SaveService _save;
        private readonly IItemVolumeProvider _volumes;
        private readonly Func<bool> _canTransferWithStorage;
        private readonly int _defaultBagCapacity;
        private readonly int _storageCapacity;
        private readonly ItemContainerModel _storage;
        private readonly Dictionary<PlayerId, ItemContainerModel> _bags = new();
        private readonly InventorySessionTracker _sessions;
        private int _bagCapacity;

        public InventoryService(
            IRequestChannel requests,
            Func<INetSession> session,
            SaveService save,
            IItemVolumeProvider volumes,
            int defaultBagCapacity = DefaultBagCapacity,
            int storageCapacity = 0,
            Func<bool> canTransferWithStorage = null)
        {
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _volumes = volumes ?? throw new ArgumentNullException(nameof(volumes));
            _canTransferWithStorage = canTransferWithStorage;
            _defaultBagCapacity = defaultBagCapacity > 0 ? defaultBagCapacity : DefaultBagCapacity;
            _bagCapacity = _defaultBagCapacity;
            _storageCapacity = storageCapacity < 0 ? 0 : storageCapacity;
            _storage = new ItemContainerModel(_volumes, _storageCapacity, allowZeroVolume: true);
            _sessions = new InventorySessionTracker(
                session,
                HandleSessionReset,
                player => GetOrCreateBag(player),
                HandlePlayerLeft);

            SyncSession();

            _requests.Register<TransferItemRequest>(HandleTransferRequest);
            EventBus<WorldOpenedEvent>.Subscribe(HandleWorldOpened);
            EventBus<WorldSavingEvent>.Subscribe(HandleWorldSaving);
            EventBus<DevCheatEvent>.Subscribe(HandleDevCheat);
        }

        public IReadOnlyItemContainer Storage
        {
            get
            {
                SyncSession();
                return _storage;
            }
        }

        public IReadOnlyItemContainer LocalBag
        {
            get
            {
                var session = SyncSession();
                if (session == null)
                {
                    return null;
                }
                if (session.IsHost)
                {
                    return GetOrCreateBag(session.LocalPlayer);
                }
                return _bags.TryGetValue(session.LocalPlayer, out var bag) ? bag : null;
            }
        }

        /// <summary>Current shared suit bag capacity in Khoi applied to all players' bags.</summary>
        public int BagCapacity
        {
            get
            {
                SyncSession();
                return _bagCapacity;
            }
        }

        public bool TryGetBag(PlayerId player, out IReadOnlyItemContainer bag)
        {
            SyncSession();
            if (_bags.TryGetValue(player, out var model))
            {
                bag = model;
                return true;
            }
            bag = null;
            return false;
        }

        public bool TryAddToBag(PlayerId player, string itemId, int amount)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return false;
            }
            var bag = GetOrCreateBag(player);
            if (!bag.TryAdd(itemId, amount, out var newAmount))
            {
                return false;
            }
            EventBus<BagChangedEvent>.Publish(new BagChangedEvent(player, itemId, amount, newAmount));
            return true;
        }

        public bool TryRemoveFromBag(PlayerId player, string itemId, int amount)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost || !_bags.TryGetValue(player, out var bag))
            {
                return false;
            }
            if (!bag.TryRemove(itemId, amount, out var newAmount))
            {
                return false;
            }
            EventBus<BagChangedEvent>.Publish(new BagChangedEvent(player, itemId, -amount, newAmount));
            return true;
        }

        public bool TryAddToStorage(string itemId, int amount)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return false;
            }
            if (!_storage.TryAdd(itemId, amount, out var newAmount))
            {
                return false;
            }
            EventBus<StorageChangedEvent>.Publish(new StorageChangedEvent(itemId, amount, newAmount));
            return true;
        }

        public bool TryRemoveFromStorage(string itemId, int amount)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return false;
            }
            if (!_storage.TryRemove(itemId, amount, out var newAmount))
            {
                return false;
            }
            EventBus<StorageChangedEvent>.Publish(new StorageChangedEvent(itemId, -amount, newAmount));
            return true;
        }

        /// <summary>Host only. Updates shared suit bag capacity in Khoi (used by bag upgrades).</summary>
        public bool SetBagCapacity(int capacity)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost || capacity <= 0)
            {
                return false;
            }
            _bagCapacity = capacity;
            foreach (var pair in _bags)
            {
                if (pair.Value.SetCapacity(capacity))
                {
                    EventBus<BagChangedEvent>.Publish(new BagChangedEvent(pair.Key, string.Empty, 0, 0));
                }
            }
            return true;
        }

        public void ApplySyncedBag(PlayerId player, IReadOnlyList<ItemStack> items, int capacity, int usedVolume)
        {
            ApplyBagSnapshot(player, items, capacity, restore: false);
        }

        public void RestoreBag(PlayerId player, IReadOnlyList<ItemStack> items, int capacity, int usedVolume)
        {
            ApplyBagSnapshot(player, items, capacity, restore: true);
        }

        private void ApplyBagSnapshot(PlayerId player, IReadOnlyList<ItemStack> items, int capacity, bool restore)
        {
            SyncSession();
            if (capacity <= 0)
            {
                return;
            }

            var hadBag = _bags.TryGetValue(player, out var bag);
            bag ??= new ItemContainerModel(_volumes, capacity);
            var previous = restore ? null : CaptureCounts(bag);
            if (!bag.TryReplaceSnapshot(items, capacity, out var changed))
            {
                return;
            }

            var capacityChanged = _bagCapacity != capacity;
            _bagCapacity = capacity;
            if (!hadBag)
            {
                _bags.Add(player, bag);
            }
            if (changed || restore)
            {
                bag.NotifyChanged();
            }
            if (restore)
            {
                EventBus<BagChangedEvent>.Publish(new BagChangedEvent(player, string.Empty, 0, 0));
            }
            else if (changed || !hadBag || capacityChanged)
            {
                PublishBagDiff(player, previous, bag);
            }
        }

        public void ApplySyncedStorage(IReadOnlyList<ItemStack> items, int capacity, int usedVolume)
        {
            SyncSession();
            var previous = CaptureCounts(_storage);
            if (_storage.ReplaceSnapshot(items, capacity))
            {
                PublishStorageDiff(previous, _storage);
            }
        }

        public void RestoreStorage(IReadOnlyList<ItemStack> items, int capacity, int usedVolume)
        {
            SyncSession();
            if (_storage.TryReplaceSnapshot(items, capacity, out _))
            {
                _storage.NotifyChanged();
                EventBus<StorageChangedEvent>.Publish(new StorageChangedEvent(string.Empty, 0, 0));
            }
        }

        public void Dispose()
        {
            _sessions.Dispose();
            _requests.Unregister<TransferItemRequest>(HandleTransferRequest);
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorldOpened);
            EventBus<WorldSavingEvent>.Unsubscribe(HandleWorldSaving);
            EventBus<DevCheatEvent>.Unsubscribe(HandleDevCheat);
        }

        private INetSession SyncSession()
        {
            return _sessions.Sync();
        }

        private void HandleSessionReset(INetSession _)
        {
            _bags.Clear();
            _bagCapacity = _defaultBagCapacity;
            _storage.ReplaceSnapshot(Array.Empty<ItemStack>(), _storageCapacity, notifyUnchanged: true);
        }

        private void HandlePlayerLeft(PlayerId player)
        {
            // Bags are session-scoped until reconnect and pinned-item recovery (GDD II.8.4) are wired.
            if (_bags.Remove(player))
            {
                EventBus<BagChangedEvent>.Publish(new BagChangedEvent(player, string.Empty, 0, 0));
            }
        }

        private void HandleTransferRequest(PlayerId sender, TransferItemRequest request)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return;
            }
            if (_canTransferWithStorage != null && !_canTransferWithStorage())
            {
                Debug.LogWarning($"Inventory: rejected transfer from {sender} during an active trip.");
                return;
            }
            if (string.IsNullOrWhiteSpace(request.ItemId) || request.Amount <= 0)
            {
                Debug.LogWarning($"Inventory: rejected invalid transfer from {sender} ({request.ItemId} x{request.Amount}).");
                return;
            }

            switch (request.Direction)
            {
                case TransferDirection.BagToStorage:
                    ApplyBagToStorage(sender, request.ItemId, request.Amount);
                    break;
                case TransferDirection.StorageToBag:
                    ApplyStorageToBag(sender, request.ItemId, request.Amount);
                    break;
                default:
                    Debug.LogWarning($"Inventory: unknown transfer direction {(int)request.Direction} from {sender}.");
                    break;
            }
        }

        private void ApplyBagToStorage(PlayerId player, string itemId, int amount)
        {
            if (!_bags.TryGetValue(player, out var bag)
                || !bag.Has(itemId, amount)
                || !_storage.CanAdd(itemId, amount))
            {
                Debug.LogWarning($"Inventory: rejected BagToStorage for {player} ({itemId} x{amount}).");
                return;
            }

            bag.TryRemove(itemId, amount, out var bagNewAmount);
            _storage.TryAdd(itemId, amount, out var storageNewAmount);
            EventBus<BagChangedEvent>.Publish(new BagChangedEvent(player, itemId, -amount, bagNewAmount));
            EventBus<StorageChangedEvent>.Publish(new StorageChangedEvent(itemId, amount, storageNewAmount));
        }

        private void ApplyStorageToBag(PlayerId player, string itemId, int amount)
        {
            if (!_storage.Has(itemId, amount))
            {
                Debug.LogWarning($"Inventory: rejected StorageToBag for {player} ({itemId} x{amount}): insufficient storage.");
                return;
            }

            var bag = GetOrCreateBag(player);
            if (!bag.CanAdd(itemId, amount))
            {
                Debug.LogWarning($"Inventory: rejected StorageToBag for {player} ({itemId} x{amount}): bag cannot fit item.");
                return;
            }

            _storage.TryRemove(itemId, amount, out var storageNewAmount);
            bag.TryAdd(itemId, amount, out var bagNewAmount);
            EventBus<StorageChangedEvent>.Publish(new StorageChangedEvent(itemId, -amount, storageNewAmount));
            EventBus<BagChangedEvent>.Publish(new BagChangedEvent(player, itemId, amount, bagNewAmount));
        }

        private void HandleWorldOpened(WorldOpenedEvent e)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return;
            }

            var hasSaved = _save.TryGet(InventorySaveData.Key, out InventorySaveData saved) && saved != null;
            _bagCapacity = hasSaved && saved.bagCapacity > 0 ? saved.bagCapacity : _defaultBagCapacity;

            var stacks = new List<ItemStack>();
            if (hasSaved && saved.storageItems != null)
            {
                for (var i = 0; i < saved.storageItems.Count; i++)
                {
                    var entry = saved.storageItems[i];
                    if (entry == null || string.IsNullOrWhiteSpace(entry.itemId) || entry.amount <= 0)
                    {
                        continue;
                    }
                    stacks.Add(new ItemStack(entry.itemId, entry.amount));
                }
            }

            _storage.RestoreSavedContents(stacks, _storageCapacity);
            EventBus<StorageChangedEvent>.Publish(new StorageChangedEvent(string.Empty, 0, 0));

            // GDD: opening or reloading a world resumes at the station save point with empty bags
            // for only the players currently in the session.
            var activePlayers = new HashSet<PlayerId> { session.LocalPlayer };
            if (session.Players != null)
            {
                for (var i = 0; i < session.Players.Count; i++)
                {
                    activePlayers.Add(session.Players[i]);
                }
            }

            var stalePlayers = new List<PlayerId>();
            foreach (var player in _bags.Keys)
            {
                if (!activePlayers.Contains(player))
                {
                    stalePlayers.Add(player);
                }
            }
            for (var i = 0; i < stalePlayers.Count; i++)
            {
                _bags.Remove(stalePlayers[i]);
            }

            var empty = Array.Empty<ItemStack>();
            foreach (var player in activePlayers)
            {
                RestoreBag(player, empty, _bagCapacity, 0);
            }
        }

        private void HandleWorldSaving(WorldSavingEvent e)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return;
            }

            var data = new InventorySaveData { bagCapacity = _bagCapacity };
            var items = _storage.Items;
            for (var i = 0; i < items.Count; i++)
            {
                data.storageItems.Add(new SavedItemStack
                {
                    itemId = items[i].ItemId,
                    amount = items[i].Amount
                });
            }
            _save.Set(InventorySaveData.Key, data);
        }

        private void HandleDevCheat(DevCheatEvent e)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost || e.Request.Cheat != DevCheat.AddItem)
            {
                return;
            }
            if (!TryAddToBag(e.Player, e.Request.ItemId, e.Request.Amount))
            {
                Debug.LogWarning($"[DevTools] AddItem rejected for {e.Player}: {e.Request.ItemId} x{e.Request.Amount}.");
            }
        }

        private ItemContainerModel GetOrCreateBag(PlayerId player)
        {
            if (!_bags.TryGetValue(player, out var bag))
            {
                bag = new ItemContainerModel(_volumes, _bagCapacity, allowZeroVolume: false);
                _bags[player] = bag;
            }
            return bag;
        }

        private static Dictionary<string, int> CaptureCounts(ItemContainerModel container)
        {
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var items = container.Items;
            for (var i = 0; i < items.Count; i++)
            {
                counts[items[i].ItemId] = items[i].Amount;
            }
            return counts;
        }

        private static void PublishBagDiff(
            PlayerId player,
            Dictionary<string, int> previous,
            ItemContainerModel current)
        {
            var published = false;
            var items = current.Items;
            for (var i = 0; i < items.Count; i++)
            {
                var stack = items[i];
                previous.TryGetValue(stack.ItemId, out var oldAmount);
                previous.Remove(stack.ItemId);
                var delta = stack.Amount - oldAmount;
                if (delta != 0)
                {
                    EventBus<BagChangedEvent>.Publish(new BagChangedEvent(player, stack.ItemId, delta, stack.Amount));
                    published = true;
                }
            }
            foreach (var removed in previous)
            {
                EventBus<BagChangedEvent>.Publish(new BagChangedEvent(player, removed.Key, -removed.Value, 0));
                published = true;
            }
            if (!published)
            {
                EventBus<BagChangedEvent>.Publish(new BagChangedEvent(player, string.Empty, 0, 0));
            }
        }

        private static void PublishStorageDiff(
            Dictionary<string, int> previous,
            ItemContainerModel current)
        {
            var published = false;
            var items = current.Items;
            for (var i = 0; i < items.Count; i++)
            {
                var stack = items[i];
                previous.TryGetValue(stack.ItemId, out var oldAmount);
                previous.Remove(stack.ItemId);
                var delta = stack.Amount - oldAmount;
                if (delta != 0)
                {
                    EventBus<StorageChangedEvent>.Publish(new StorageChangedEvent(stack.ItemId, delta, stack.Amount));
                    published = true;
                }
            }
            foreach (var removed in previous)
            {
                EventBus<StorageChangedEvent>.Publish(new StorageChangedEvent(removed.Key, -removed.Value, 0));
                published = true;
            }
            if (!published)
            {
                EventBus<StorageChangedEvent>.Publish(new StorageChangedEvent(string.Empty, 0, 0));
            }
        }
    }
}
