using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Inventory;
using UnityEngine;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Owns per-player tool belts and shared suit rack slot count. On the host it executes
    /// IToolBeltAuthority mutations, Equip/Unequip/SelectSlot requests, and world save/load of
    /// slot count. On clients mutations are rejected and state arrives through ISyncedToolBelt.
    /// </summary>
    public sealed class ToolBeltService : IToolBeltAuthority, ISyncedToolBelt, IDisposable
    {
        /// <summary>GDD Player/Upgrade tier 0 tool belt slot count (tiers 0..2: 3, 4, 5).</summary>
        public const int DefaultSlotCount = 3;

        private readonly IRequestChannel _requests;
        private readonly SaveService _save;
        private readonly IToolCatalogProvider _catalog;
        private readonly int _defaultSlotCount;
        private readonly Func<bool> _canModifyEquipment;
        private readonly Dictionary<PlayerId, ToolBeltModel> _belts = new();
        private readonly InventorySessionTracker _sessions;
        private int _slotCount;

        public ToolBeltService(
            IRequestChannel requests,
            Func<INetSession> session,
            SaveService save,
            IToolCatalogProvider catalog,
            int defaultSlotCount = DefaultSlotCount,
            Func<bool> canModifyEquipment = null)
        {
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _defaultSlotCount = defaultSlotCount > 0 ? defaultSlotCount : DefaultSlotCount;
            _slotCount = _defaultSlotCount;
            _canModifyEquipment = canModifyEquipment;
            _sessions = new InventorySessionTracker(
                session,
                HandleSessionReset,
                player => GetOrCreateBelt(player),
                player => _belts.Remove(player));

            SyncSession();

            _requests.Register<EquipToolRequest>(HandleEquipRequest);
            _requests.Register<UnequipToolRequest>(HandleUnequipRequest);
            _requests.Register<SelectToolSlotRequest>(HandleSelectSlotRequest);
            EventBus<WorldOpenedEvent>.Subscribe(HandleWorldOpened);
            EventBus<WorldSavingEvent>.Subscribe(HandleWorldSaving);
        }

        /// <summary>Current shared suit rack slot count applied to all players' belts.</summary>
        public int SlotCount
        {
            get
            {
                SyncSession();
                return _slotCount;
            }
        }

        public IReadOnlyToolBelt LocalBelt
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
                    return GetOrCreateBelt(session.LocalPlayer);
                }
                return _belts.TryGetValue(session.LocalPlayer, out var belt) ? belt : null;
            }
        }

        public bool TryGetBelt(PlayerId player, out IReadOnlyToolBelt belt)
        {
            SyncSession();
            if (_belts.TryGetValue(player, out var model))
            {
                belt = model;
                return true;
            }
            belt = null;
            return false;
        }

        public bool TryEquipTool(PlayerId player, int slotIndex, string toolId)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost || !IsEquipmentModificationAllowed())
            {
                return false;
            }
            var belt = GetOrCreateBelt(player);
            if (!belt.TryEquip(slotIndex, toolId, out var activeToolChanged, out var previousActiveToolId))
            {
                return false;
            }
            EventBus<ToolBeltChangedEvent>.Publish(new ToolBeltChangedEvent(player, belt.SlotCount));
            if (activeToolChanged)
            {
                EventBus<ActiveToolSlotChangedEvent>.Publish(new ActiveToolSlotChangedEvent(
                    player,
                    belt.ActiveSlotIndex,
                    belt.ActiveSlotIndex,
                    previousActiveToolId,
                    belt.ActiveToolId));
            }
            return true;
        }

        public bool TryUnequipTool(PlayerId player, int slotIndex)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost || !IsEquipmentModificationAllowed())
            {
                return false;
            }
            var belt = GetOrCreateBelt(player);
            if (!belt.TryUnequip(slotIndex, out var activeToolChanged, out var previousActiveToolId))
            {
                return false;
            }
            EventBus<ToolBeltChangedEvent>.Publish(new ToolBeltChangedEvent(player, belt.SlotCount));
            if (activeToolChanged)
            {
                EventBus<ActiveToolSlotChangedEvent>.Publish(new ActiveToolSlotChangedEvent(
                    player,
                    belt.ActiveSlotIndex,
                    belt.ActiveSlotIndex,
                    previousActiveToolId,
                    belt.ActiveToolId));
            }
            return true;
        }

        public bool TrySelectSlot(PlayerId player, int slotIndex)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return false;
            }
            var belt = GetOrCreateBelt(player);
            if (!belt.TrySelectSlot(slotIndex, out var previousSlotIndex, out var previousToolId))
            {
                return false;
            }
            EventBus<ActiveToolSlotChangedEvent>.Publish(new ActiveToolSlotChangedEvent(
                player,
                previousSlotIndex,
                belt.ActiveSlotIndex,
                previousToolId,
                belt.ActiveToolId));
            return true;
        }

        public bool SetSlotCount(int slotCount)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost || slotCount < 1)
            {
                return false;
            }
            _slotCount = slotCount;
            foreach (var pair in _belts)
            {
                var belt = pair.Value;
                if (!belt.SetSlotCount(slotCount, out var activeChanged, out var previousSlotIndex, out var previousToolId))
                {
                    continue;
                }
                EventBus<ToolBeltChangedEvent>.Publish(new ToolBeltChangedEvent(pair.Key, belt.SlotCount));
                if (activeChanged)
                {
                    EventBus<ActiveToolSlotChangedEvent>.Publish(new ActiveToolSlotChangedEvent(
                        pair.Key,
                        previousSlotIndex,
                        belt.ActiveSlotIndex,
                        previousToolId,
                        belt.ActiveToolId));
                }
            }
            return true;
        }

        public void ApplySyncedBelt(PlayerId player, IReadOnlyList<string> slots, int activeSlotIndex)
        {
            SyncSession();
            if (slots != null && slots.Count > 0)
            {
                _slotCount = slots.Count;
            }

            var hadBelt = _belts.TryGetValue(player, out var existing);
            var previousSlots = hadBelt ? CaptureSlots(existing) : null;
            var previousSlotIndex = hadBelt ? existing.ActiveSlotIndex : -1;
            var previousToolId = hadBelt ? existing.ActiveToolId : string.Empty;

            var belt = GetOrCreateBelt(player);
            belt.ReplaceSnapshot(slots, activeSlotIndex);

            if (!hadBelt || SlotsDiffer(previousSlots, belt.Slots))
            {
                EventBus<ToolBeltChangedEvent>.Publish(new ToolBeltChangedEvent(player, belt.SlotCount));
            }

            if (!hadBelt
                || previousSlotIndex != belt.ActiveSlotIndex
                || !string.Equals(previousToolId, belt.ActiveToolId, StringComparison.Ordinal))
            {
                EventBus<ActiveToolSlotChangedEvent>.Publish(new ActiveToolSlotChangedEvent(
                    player,
                    previousSlotIndex,
                    belt.ActiveSlotIndex,
                    previousToolId,
                    belt.ActiveToolId));
            }
        }

        public void RestoreBelt(PlayerId player, IReadOnlyList<string> slots, int activeSlotIndex)
        {
            SyncSession();
            if (slots != null && slots.Count > 0)
            {
                _slotCount = slots.Count;
            }

            var hadBelt = _belts.TryGetValue(player, out var existing);
            var previousSlotIndex = hadBelt ? existing.ActiveSlotIndex : -1;
            var previousToolId = hadBelt ? existing.ActiveToolId : string.Empty;

            var belt = GetOrCreateBelt(player);
            belt.ReplaceSnapshot(slots, activeSlotIndex, notifyUnchanged: true);
            EventBus<ToolBeltChangedEvent>.Publish(new ToolBeltChangedEvent(player, belt.SlotCount));
            EventBus<ActiveToolSlotChangedEvent>.Publish(new ActiveToolSlotChangedEvent(
                player,
                previousSlotIndex,
                belt.ActiveSlotIndex,
                previousToolId,
                belt.ActiveToolId));
        }

        public void Dispose()
        {
            _sessions.Dispose();
            _requests.Unregister<EquipToolRequest>(HandleEquipRequest);
            _requests.Unregister<UnequipToolRequest>(HandleUnequipRequest);
            _requests.Unregister<SelectToolSlotRequest>(HandleSelectSlotRequest);
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorldOpened);
            EventBus<WorldSavingEvent>.Unsubscribe(HandleWorldSaving);
        }

        private bool IsEquipmentModificationAllowed()
        {
            return _canModifyEquipment == null || _canModifyEquipment();
        }

        private INetSession SyncSession()
        {
            return _sessions.Sync();
        }

        private void HandleSessionReset(INetSession _)
        {
            _belts.Clear();
            _slotCount = _defaultSlotCount;
        }

        private void HandleEquipRequest(PlayerId sender, EquipToolRequest request)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return;
            }
            if (!TryEquipTool(sender, request.SlotIndex, request.ToolId))
            {
                Debug.LogWarning($"ToolBelt: rejected EquipToolRequest from {sender} (slot {request.SlotIndex}, tool '{request.ToolId}').");
            }
        }

        private void HandleUnequipRequest(PlayerId sender, UnequipToolRequest request)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return;
            }
            if (!TryUnequipTool(sender, request.SlotIndex))
            {
                Debug.LogWarning($"ToolBelt: rejected UnequipToolRequest from {sender} (slot {request.SlotIndex}).");
            }
        }

        private void HandleSelectSlotRequest(PlayerId sender, SelectToolSlotRequest request)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return;
            }
            if (!TrySelectSlot(sender, request.SlotIndex))
            {
                Debug.LogWarning($"ToolBelt: rejected SelectToolSlotRequest from {sender} (slot {request.SlotIndex}).");
            }
        }

        private void HandleWorldOpened(WorldOpenedEvent e)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return;
            }

            var hasSaved = _save.TryGet(ToolBeltSaveData.Key, out ToolBeltSaveData saved) && saved != null;
            _slotCount = hasSaved && saved.slotCount > 0 ? saved.slotCount : _defaultSlotCount;

            var activePlayers = new HashSet<PlayerId> { session.LocalPlayer };
            if (session.Players != null)
            {
                for (var i = 0; i < session.Players.Count; i++)
                {
                    activePlayers.Add(session.Players[i]);
                }
            }

            var stalePlayers = new List<PlayerId>();
            foreach (var player in _belts.Keys)
            {
                if (!activePlayers.Contains(player))
                {
                    stalePlayers.Add(player);
                }
            }
            for (var i = 0; i < stalePlayers.Count; i++)
            {
                _belts.Remove(stalePlayers[i]);
            }

            var starterSlots = ToolBeltModel.CreateStarterSlots(_catalog, _slotCount, _catalog.StarterToolIds);
            foreach (var player in activePlayers)
            {
                RestoreBelt(player, starterSlots, 0);
            }
        }

        private void HandleWorldSaving(WorldSavingEvent e)
        {
            var session = SyncSession();
            if (session == null || !session.IsHost)
            {
                return;
            }
            _save.Set(ToolBeltSaveData.Key, new ToolBeltSaveData { slotCount = _slotCount });
        }

        private ToolBeltModel GetOrCreateBelt(PlayerId player)
        {
            if (!_belts.TryGetValue(player, out var belt))
            {
                belt = new ToolBeltModel(_catalog, _slotCount, _catalog.StarterToolIds);
                _belts[player] = belt;
            }
            return belt;
        }

        private static string[] CaptureSlots(IReadOnlyToolBelt belt)
        {
            var copy = new string[belt.Slots.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = belt.Slots[i];
            }
            return copy;
        }

        private static bool SlotsDiffer(string[] previous, IReadOnlyList<string> current)
        {
            if (previous == null || previous.Length != current.Count)
            {
                return true;
            }
            for (var i = 0; i < previous.Length; i++)
            {
                if (!string.Equals(previous[i], current[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
