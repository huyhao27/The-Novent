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
    /// the local bag and shared storage, test bag-full rejection, stack merging, send
    /// TransferItemRequest, and equip/unequip/select tool belt slots and slot counts while
    /// inspecting Inventory and ToolBelt events.
    /// </summary>
    public sealed class DevInventoryPanel : MonoBehaviour
    {
        private const int MaxLogLines = 8;

        [SerializeField] private InventoryConfig _config;

        private IInventory _inventory;
        private IInventoryAuthority _authority;
        private IToolBelt _toolBelt;
        private IToolBeltAuthority _toolBeltAuthority;
        private IRequestChannel _requests;
        private IReadOnlyList<ItemVolumeEntry> _catalog;
        private IReadOnlyList<ToolEntry> _toolCatalog;
        private readonly List<string> _eventLog = new();
        private int _selectedIndex;
        private int _selectedToolIndex;
        private string _customItemId = "";
        private string _amountText = "1";
        private string _lastStatus = "Ready.";

        private void Awake()
        {
            _inventory = Services.Get<IInventory>();
            _authority = Services.Get<IInventoryAuthority>();
            _toolBelt = Services.Get<IToolBelt>();
            _toolBeltAuthority = Services.Get<IToolBeltAuthority>();
            _requests = Services.Get<IRequestChannel>();
            _catalog = _config != null && _config.Items.Count > 0
                ? _config.Items
                : ItemVolumeTable.CreateDefaultEntries();
            _toolCatalog = _config != null && _config.Tools.Count > 0
                ? _config.Tools
                : ToolCatalogTable.CreateDefaultEntries();
        }

        private void OnEnable()
        {
            EventBus<BagChangedEvent>.Subscribe(HandleBagChanged);
            EventBus<StorageChangedEvent>.Subscribe(HandleStorageChanged);
            EventBus<ToolBeltChangedEvent>.Subscribe(HandleToolBeltChanged);
            EventBus<ActiveToolSlotChangedEvent>.Subscribe(HandleActiveToolSlotChanged);
        }

        private void OnDisable()
        {
            EventBus<BagChangedEvent>.Unsubscribe(HandleBagChanged);
            EventBus<StorageChangedEvent>.Unsubscribe(HandleStorageChanged);
            EventBus<ToolBeltChangedEvent>.Unsubscribe(HandleToolBeltChanged);
            EventBus<ActiveToolSlotChangedEvent>.Unsubscribe(HandleActiveToolSlotChanged);
        }

        private void HandleBagChanged(BagChangedEvent e)
        {
            AppendLog($"BagChanged [{e.Player}] {e.ItemId} delta={e.Delta} new={e.NewAmount}");
        }

        private void HandleStorageChanged(StorageChangedEvent e)
        {
            AppendLog($"StorageChanged {e.ItemId} delta={e.Delta} new={e.NewAmount}");
        }

        private void HandleToolBeltChanged(ToolBeltChangedEvent e)
        {
            AppendLog($"ToolBeltChanged [{e.Player}] slots={e.SlotCount}");
        }

        private void HandleActiveToolSlotChanged(ActiveToolSlotChangedEvent e)
        {
            var prev = string.IsNullOrEmpty(e.PreviousToolId) ? "(empty)" : e.PreviousToolId;
            var curr = string.IsNullOrEmpty(e.CurrentToolId) ? "(empty)" : e.CurrentToolId;
            AppendLog($"ActiveToolChanged [{e.Player}] {e.PreviousSlotIndex}({prev}) -> {e.CurrentSlotIndex}({curr})");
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

            DrawToolBeltArea();
        }

        private void DrawToolBeltArea()
        {
            var belt = _toolBelt.LocalBelt;
            GUILayout.BeginArea(new Rect(930, 10, 340, 620), GUI.skin.box);
            GUILayout.Label($"TOOL BELT  |  Slots: {_toolBelt.SlotCount}");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("3 slots (T0)"))
            {
                _lastStatus = _toolBeltAuthority.SetSlotCount(3) ? "Set belt slots to 3." : "REJECTED SetSlotCount(3).";
            }
            if (GUILayout.Button("4 slots (T1)"))
            {
                _lastStatus = _toolBeltAuthority.SetSlotCount(4) ? "Set belt slots to 4." : "REJECTED SetSlotCount(4).";
            }
            if (GUILayout.Button("5 slots (T2)"))
            {
                _lastStatus = _toolBeltAuthority.SetSlotCount(5) ? "Set belt slots to 5." : "REJECTED SetSlotCount(5).";
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("Tool catalog (click to select):");
            if (_toolCatalog.Count > 0)
            {
                _selectedToolIndex = Mathf.Clamp(_selectedToolIndex, 0, _toolCatalog.Count - 1);
            }
            for (var i = 0; i < _toolCatalog.Count; i++)
            {
                var entry = _toolCatalog[i];
                var marker = i == _selectedToolIndex ? "> " : "  ";
                if (GUILayout.Button($"{marker}{entry.ToolId} — {entry.DisplayName}"))
                {
                    _selectedToolIndex = i;
                }
            }

            var selectedToolId = _toolCatalog.Count > 0 ? _toolCatalog[_selectedToolIndex].ToolId : string.Empty;

            GUILayout.Space(8);
            if (belt == null)
            {
                GUILayout.Label("LOCAL BELT: (none)");
                GUILayout.EndArea();
                return;
            }

            var activeLabel = string.IsNullOrEmpty(belt.ActiveToolId) ? "(empty)" : belt.ActiveToolId;
            GUILayout.Label($"Active: [{belt.ActiveSlotIndex}] {activeLabel}");
            GUILayout.Space(4);

            for (var i = 0; i < belt.SlotCount; i++)
            {
                var slotTool = belt.GetToolAt(i);
                var label = string.IsNullOrEmpty(slotTool) ? "(empty)" : slotTool;
                var activeMark = i == belt.ActiveSlotIndex ? "*" : " ";

                GUILayout.BeginHorizontal();
                GUILayout.Label($"{activeMark}[{i}] {label}", GUILayout.Width(145));
                if (GUILayout.Button("Use", GUILayout.Width(48)))
                {
                    _requests.Send(new SelectToolSlotRequest { SlotIndex = i });
                    _lastStatus = $"Sent SelectSlot {i}.";
                }
                if (GUILayout.Button("Equip", GUILayout.Width(58)))
                {
                    _requests.Send(new EquipToolRequest { SlotIndex = i, ToolId = selectedToolId });
                    _lastStatus = $"Sent Equip {selectedToolId} -> slot {i}.";
                }
                if (GUILayout.Button("Clear", GUILayout.Width(55)))
                {
                    _requests.Send(new UnequipToolRequest { SlotIndex = i });
                    _lastStatus = $"Sent Unequip slot {i}.";
                }
                GUILayout.EndHorizontal();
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
