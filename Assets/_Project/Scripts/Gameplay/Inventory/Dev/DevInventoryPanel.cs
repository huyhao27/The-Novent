using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Inventory;
using UnityEngine;

namespace Novent.Gameplay.Inventory.Dev
{
    /// <summary>
    /// Standalone test panel for Scenes/Dev/Inventory_Test: lets a developer add/remove items in
    /// the local bag and shared storage, test bag-full rejection, stack merging, and send
    /// TransferItemRequest through IRequestChannel while inspecting BagChangedEvent/StorageChangedEvent.
    /// </summary>
    public sealed class DevInventoryPanel : MonoBehaviour
    {
        private const int MaxLogLines = 8;

        [SerializeField] private InventoryConfig _config;

        private IInventory _inventory;
        private IInventoryAuthority _authority;
        private IRequestChannel _requests;
        private IReadOnlyList<ItemVolumeEntry> _catalog;
        private readonly List<string> _eventLog = new();
        private int _selectedIndex;
        private string _customItemId = "";
        private string _amountText = "1";
        private string _lastStatus = "Ready.";

        private void Awake()
        {
            _inventory = Services.Get<IInventory>();
            _authority = Services.Get<IInventoryAuthority>();
            _requests = Services.Get<IRequestChannel>();
            _catalog = _config != null && _config.Items.Count > 0
                ? _config.Items
                : ItemVolumeTable.CreateDefaultEntries();
        }

        private void OnEnable()
        {
            EventBus<BagChangedEvent>.Subscribe(HandleBagChanged);
            EventBus<StorageChangedEvent>.Subscribe(HandleStorageChanged);
        }

        private void OnDisable()
        {
            EventBus<BagChangedEvent>.Unsubscribe(HandleBagChanged);
            EventBus<StorageChangedEvent>.Unsubscribe(HandleStorageChanged);
        }

        private void HandleBagChanged(BagChangedEvent e)
        {
            AppendLog($"BagChanged [{e.Player}] {e.ItemId} delta={e.Delta} new={e.NewAmount}");
        }

        private void HandleStorageChanged(StorageChangedEvent e)
        {
            AppendLog($"StorageChanged {e.ItemId} delta={e.Delta} new={e.NewAmount}");
        }

        private void AppendLog(string line)
        {
            _eventLog.Insert(0, line);
            if (_eventLog.Count > MaxLogLines)
            {
                _eventLog.RemoveAt(_eventLog.Count - 1);
            }
        }

        private void OnGUI()
        {
            var session = Services.Get<INetSession>();
            var bag = _inventory.LocalBag;
            var storage = _inventory.Storage;

            GUILayout.BeginArea(new Rect(10, 10, 460, 620), GUI.skin.box);
            GUILayout.Label($"Inventory Dev Test  |  Host: {session.IsHost}  |  Local: {session.LocalPlayer}");

            GUILayout.Space(6);
            GUILayout.Label("Item catalog (click to select):");
            if (_catalog.Count > 0)
            {
                _selectedIndex = Mathf.Clamp(_selectedIndex, 0, _catalog.Count - 1);
            }
            for (var i = 0; i < _catalog.Count; i++)
            {
                var entry = _catalog[i];
                var marker = i == _selectedIndex && string.IsNullOrWhiteSpace(_customItemId) ? "> " : "  ";
                if (GUILayout.Button($"{marker}{entry.ItemId} — {entry.DisplayName} ({entry.Volume} Khoi)"))
                {
                    _selectedIndex = i;
                    _customItemId = "";
                }
            }

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Custom ID (optional):", GUILayout.Width(135));
            _customItemId = GUILayout.TextField(_customItemId);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Amount:", GUILayout.Width(60));
            _amountText = GUILayout.TextField(_amountText, GUILayout.Width(60));
            if (GUILayout.Button("1"))
            {
                _amountText = "1";
            }
            if (GUILayout.Button("5"))
            {
                _amountText = "5";
            }
            if (GUILayout.Button("20"))
            {
                _amountText = "20";
            }
            if (GUILayout.Button("50"))
            {
                _amountText = "50";
            }
            GUILayout.EndHorizontal();

            var itemId = GetActiveItemId();
            var amount = ParseAmount();

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Add to Bag"))
            {
                var ok = _authority.TryAddToBag(session.LocalPlayer, itemId, amount);
                _lastStatus = ok ? $"Added {itemId} x{amount} to Bag." : $"REJECTED Add to Bag ({itemId} x{amount}) — full or invalid.";
            }
            if (GUILayout.Button("Remove from Bag"))
            {
                var ok = _authority.TryRemoveFromBag(session.LocalPlayer, itemId, amount);
                _lastStatus = ok ? $"Removed {itemId} x{amount} from Bag." : $"REJECTED Remove from Bag ({itemId} x{amount}).";
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Add to Storage"))
            {
                var ok = _authority.TryAddToStorage(itemId, amount);
                _lastStatus = ok ? $"Added {itemId} x{amount} to Storage." : $"REJECTED Add to Storage ({itemId} x{amount}).";
            }
            if (GUILayout.Button("Remove from Storage"))
            {
                var ok = _authority.TryRemoveFromStorage(itemId, amount);
                _lastStatus = ok ? $"Removed {itemId} x{amount} from Storage." : $"REJECTED Remove from Storage ({itemId} x{amount}).";
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Request: Bag -> Storage"))
            {
                _requests.Send(new TransferItemRequest
                {
                    Direction = TransferDirection.BagToStorage,
                    ItemId = itemId,
                    Amount = amount
                });
                _lastStatus = $"Sent Transfer Bag -> Storage ({itemId} x{amount}).";
            }
            if (GUILayout.Button("Request: Storage -> Bag"))
            {
                _requests.Send(new TransferItemRequest
                {
                    Direction = TransferDirection.StorageToBag,
                    ItemId = itemId,
                    Amount = amount
                });
                _lastStatus = $"Sent Transfer Storage -> Bag ({itemId} x{amount}).";
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label($"Status: {_lastStatus}");
            GUILayout.EndArea();

            GUILayout.BeginArea(new Rect(480, 10, 440, 620), GUI.skin.box);
            if (bag != null)
            {
                GUILayout.Label($"LOCAL BAG: {bag.UsedVolume} / {bag.Capacity} Khoi  ({bag.Items.Count} stacks)");
                DrawStacks(bag.Items);
            }
            else
            {
                GUILayout.Label("LOCAL BAG: (none)");
            }

            GUILayout.Space(10);
            var storageCapLabel = storage.Capacity <= 0 ? "Unlimited" : $"{storage.Capacity} Khoi";
            GUILayout.Label($"SHARED STORAGE: {storage.UsedVolume} Khoi ({storageCapLabel}, {storage.Items.Count} stacks)");
            DrawStacks(storage.Items);

            GUILayout.Space(10);
            GUILayout.Label("Recent Events:");
            for (var i = 0; i < _eventLog.Count; i++)
            {
                GUILayout.Label(_eventLog[i]);
            }
            GUILayout.EndArea();
        }

        private string GetActiveItemId()
        {
            if (!string.IsNullOrWhiteSpace(_customItemId))
            {
                return _customItemId.Trim();
            }
            if (_catalog.Count == 0)
            {
                return string.Empty;
            }
            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, _catalog.Count - 1);
            return _catalog[_selectedIndex].ItemId;
        }

        private int ParseAmount()
        {
            return int.TryParse(_amountText, out var parsed) ? parsed : 0;
        }

        private void DrawStacks(IReadOnlyList<ItemStack> items)
        {
            if (items.Count == 0)
            {
                GUILayout.Label("  (empty)");
                return;
            }
            for (var i = 0; i < items.Count; i++)
            {
                var stack = items[i];
                GUILayout.Label($"  - {stack.ItemId} x{stack.Amount}");
            }
        }
    }
}
