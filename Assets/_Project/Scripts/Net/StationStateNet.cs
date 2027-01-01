using System;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Shop;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Unity.Netcode;
using UnityEngine;

namespace Novent.Net
{
    /// <summary>Station inventory and permissions travel together on the persistent WorldState prefab.</summary>
    public sealed class StationStateNet : NetworkBehaviour
    {
        [Serializable]
        private sealed class Snapshot
        {
            public string Rooms;
            public string Shop;
            public string Equipment;
            public string Storage;
        }

        private readonly StationStateData _state = new();
        private StationStateSection<IStation> _rooms;
        private StationStateSection<IShop> _shop;
        private StationStateSection<IEquipment> _equipment;
        private StationStateSection<IStorage> _storage;
        private INetSession _session;
        private Snapshot _applied = new();
        private bool _isDirty;

        public override void OnNetworkSpawn()
        {
            Services.TryGet(out _rooms);
            Services.TryGet(out _shop);
            Services.TryGet(out _equipment);
            Services.TryGet(out _storage);
            if (!IsServer)
            {
                _state.Changed += Apply;
                Apply(_state.Json);
                return;
            }

            _session = Services.Get<INetSession>();
            _session.PlayerJoined += HandlePlayer;
            _session.PlayerLeft += HandlePlayer;
            EventBus<StorageChangedEvent>.Subscribe(HandleStorage);
            EventBus<EquipmentChangedEvent>.Subscribe(HandleEquipment);
            EventBus<RoomRepairedEvent>.Subscribe(HandleRoom);
            EventBus<ItemBoughtEvent>.Subscribe(HandleBought);
            EventBus<DayStartedEvent>.Subscribe(HandleDay);
            EventBus<StoryChangedEvent>.Subscribe(HandleStory);
            EventBus<WorldOpenedEvent>.Subscribe(HandleWorld);
            WriteSnapshot();
        }

        public override void OnNetworkDespawn()
        {
            _state.Changed -= Apply;
            if (_session != null)
            {
                _session.PlayerJoined -= HandlePlayer;
                _session.PlayerLeft -= HandlePlayer;
                EventBus<StorageChangedEvent>.Unsubscribe(HandleStorage);
                EventBus<EquipmentChangedEvent>.Unsubscribe(HandleEquipment);
                EventBus<RoomRepairedEvent>.Unsubscribe(HandleRoom);
                EventBus<ItemBoughtEvent>.Unsubscribe(HandleBought);
                EventBus<DayStartedEvent>.Unsubscribe(HandleDay);
                EventBus<StoryChangedEvent>.Unsubscribe(HandleStory);
                EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorld);
                _session = null;
            }
            else
            {
                Apply(null);
            }
        }

        public void Refresh()
        {
            if (IsSpawned && IsServer)
            {
                WriteSnapshot();
            }
        }

        private void LateUpdate()
        {
            if (_isDirty)
            {
                Refresh();
            }
        }

        private void WriteSnapshot()
        {
            _isDirty = false;
            var snapshot = new Snapshot
            {
                Rooms = _rooms?.Capture(),
                Shop = _shop?.Capture(),
                Equipment = _equipment?.Capture(),
                Storage = _storage?.Capture()
            };
            _state.Set(JsonUtility.ToJson(snapshot));
        }

        private void Apply(string json)
        {
            var snapshot = string.IsNullOrEmpty(json) ? new Snapshot() : JsonUtility.FromJson<Snapshot>(json);
            if (snapshot.Rooms != _applied.Rooms)
            {
                _rooms?.Apply(snapshot.Rooms);
            }
            if (snapshot.Shop != _applied.Shop)
            {
                _shop?.Apply(snapshot.Shop);
            }
            if (snapshot.Equipment != _applied.Equipment)
            {
                _equipment?.Apply(snapshot.Equipment);
            }
            if (snapshot.Storage != _applied.Storage)
            {
                _storage?.Apply(snapshot.Storage);
            }
            _applied = snapshot;
            EventBus<StationStateChangedEvent>.Publish(new StationStateChangedEvent());
        }

        private void HandlePlayer(PlayerId player) => _isDirty = true;
        private void HandleStorage(StorageChangedEvent e) => _isDirty = true;
        private void HandleEquipment(EquipmentChangedEvent e) => _isDirty = true;
        private void HandleRoom(RoomRepairedEvent e) => _isDirty = true;
        private void HandleBought(ItemBoughtEvent e) => _isDirty = true;
        private void HandleDay(DayStartedEvent e) => _isDirty = true;
        private void HandleStory(StoryChangedEvent e) => _isDirty = true;
        private void HandleWorld(WorldOpenedEvent e) => _isDirty = true;
    }
}
