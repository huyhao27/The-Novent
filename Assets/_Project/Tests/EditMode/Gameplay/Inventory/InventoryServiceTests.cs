using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Inventory;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Inventory;
using Novent.Gameplay.Worlds;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.Gameplay.Inventory
{
    public class InventoryServiceTests
    {
        private sealed class TestDayCycle : IDayCycle
        {
            public int Day => 1;
            public DayPhase Phase => DayPhase.Preparation;
            public int TripsTaken => 0;
            public bool IsTripActive { get; set; }
            public bool CanStartTrip => !IsTripActive;
        }

        private sealed class TestSession : INetSession
        {
            private readonly List<PlayerId> _players = new() { PlayerId.Local };

            public bool IsHost { get; set; } = true;
            public PlayerId LocalPlayer { get; set; } = PlayerId.Local;
            public IReadOnlyList<PlayerId> Players => _players;
            public int WorldSeed => 123;
            public event Action<PlayerId> PlayerJoined;
            public event Action<PlayerId> PlayerLeft;

            public void RaisePlayerJoined(PlayerId player)
            {
                if (!_players.Contains(player))
                {
                    _players.Add(player);
                }
                PlayerJoined?.Invoke(player);
            }

            public void RaisePlayerLeft(PlayerId player)
            {
                _players.Remove(player);
                PlayerLeft?.Invoke(player);
            }

            public void SetPlayers(params PlayerId[] players)
            {
                _players.Clear();
                _players.AddRange(players);
            }
        }

        private readonly List<BagChangedEvent> _bagEvents = new();
        private readonly List<StorageChangedEvent> _storageEvents = new();
        private RequestChannel _requests;
        private TestSession _session;
        private MemorySaveStore _store;
        private SaveService _save;
        private WorldLibrary _worlds;
        private ItemVolumeTable _volumes;
        private InventoryService _service;

        [SetUp]
        public void SetUp()
        {
            _bagEvents.Clear();
            _storageEvents.Clear();
            _requests = new RequestChannel(() => _session.LocalPlayer);
            _session = new TestSession();
            _store = new MemorySaveStore();
            _save = new SaveService(_store);
            _worlds = new WorldLibrary(_store, _save, () => _session);
            _volumes = ItemVolumeTable.CreateDefault();
            _service = new InventoryService(_requests, () => _session, _save, _volumes, 80, 0);

            EventBus<BagChangedEvent>.Subscribe(_bagEvents.Add);
            EventBus<StorageChangedEvent>.Subscribe(_storageEvents.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _service?.Dispose();
            EventBusRegistry.ClearAll();
            Services.Reset();
        }

        [Test]
        public void LocalBag_StartsEmptyWithDefaultCapacityOnHost()
        {
            Assert.That(_service.LocalBag, Is.Not.Null);
            Assert.That(_service.LocalBag.Capacity, Is.EqualTo(80));
            Assert.That(_service.LocalBag.UsedVolume, Is.EqualTo(0));
            Assert.That(_service.Storage.Capacity, Is.EqualTo(0));
        }

        [Test]
        public void TryAddAndRemoveBag_OnHost_UpdatesBagAndPublishesEvents()
        {
            Assert.That(_service.TryAddToBag(PlayerId.Local, "RES-103", 5), Is.True);
            Assert.That(_service.TryAddToBag(PlayerId.Local, "RES-103", 3), Is.True);
            Assert.That(_service.TryRemoveFromBag(PlayerId.Local, "RES-103", 2), Is.True);

            Assert.That(_service.LocalBag.GetCount("RES-103"), Is.EqualTo(6));
            Assert.That(_service.LocalBag.UsedVolume, Is.EqualTo(12));
            Assert.That(_bagEvents, Has.Count.EqualTo(3));
            Assert.That(_bagEvents[0].Delta, Is.EqualTo(5));
            Assert.That(_bagEvents[1].Delta, Is.EqualTo(3));
            Assert.That(_bagEvents[1].NewAmount, Is.EqualTo(8));
            Assert.That(_bagEvents[2].Delta, Is.EqualTo(-2));
            Assert.That(_bagEvents[2].NewAmount, Is.EqualTo(6));
        }

        [Test]
        public void TryAddToBag_WhenFull_ReturnsFalseAndPublishesNothing()
        {
            Assert.That(_service.TryAddToBag(PlayerId.Local, "RES-103", 40), Is.True); // 80/80 Khoi
            _bagEvents.Clear();

            Assert.That(_service.TryAddToBag(PlayerId.Local, "RES-101", 1), Is.False);
            Assert.That(_service.LocalBag.UsedVolume, Is.EqualTo(80));
            Assert.That(_bagEvents, Is.Empty);
        }

        [Test]
        public void OnClient_AuthorityAndRequestsAreRejected()
        {
            _session.IsHost = false;

            Assert.That(_service.TryAddToBag(PlayerId.Local, "RES-101", 1), Is.False);
            Assert.That(_service.TryRemoveFromBag(PlayerId.Local, "RES-101", 1), Is.False);
            Assert.That(_service.TryAddToStorage("RES-101", 1), Is.False);
            Assert.That(_service.TryRemoveFromStorage("RES-101", 1), Is.False);
            Assert.That(_service.SetBagCapacity(100), Is.False);

            _requests.Send(new TransferItemRequest
            {
                Direction = TransferDirection.BagToStorage,
                ItemId = "RES-101",
                Amount = 1
            });

            EventBus<DevCheatEvent>.Publish(new DevCheatEvent(PlayerId.Local, new DevCheatRequest
            {
                Cheat = DevCheat.AddItem,
                ItemId = "RES-101",
                Amount = 5
            }));

            Assert.That(_bagEvents, Is.Empty);
            Assert.That(_storageEvents, Is.Empty);
        }

        [Test]
        public void TransferRequest_BagToStorageAndBack_MovesItemsAtomically()
        {
            _service.TryAddToBag(PlayerId.Local, "RES-101", 10);
            _bagEvents.Clear();
            _storageEvents.Clear();

            _requests.Send(new TransferItemRequest
            {
                Direction = TransferDirection.BagToStorage,
                ItemId = "RES-101",
                Amount = 4
            });

            Assert.That(_service.LocalBag.GetCount("RES-101"), Is.EqualTo(6));
            Assert.That(_service.Storage.GetCount("RES-101"), Is.EqualTo(4));
            Assert.That(_bagEvents, Has.Count.EqualTo(1));
            Assert.That(_bagEvents[0].Delta, Is.EqualTo(-4));
            Assert.That(_storageEvents, Has.Count.EqualTo(1));
            Assert.That(_storageEvents[0].Delta, Is.EqualTo(4));

            _requests.Send(new TransferItemRequest
            {
                Direction = TransferDirection.StorageToBag,
                ItemId = "RES-101",
                Amount = 2
            });

            Assert.That(_service.LocalBag.GetCount("RES-101"), Is.EqualTo(8));
            Assert.That(_service.Storage.GetCount("RES-101"), Is.EqualTo(2));
        }

        [Test]
        public void TransferRequest_StorageToBagWhenBagFull_LeavesStorageUntouched()
        {
            _service.TryAddToBag(PlayerId.Local, "RES-103", 40); // 80/80 full
            _service.TryAddToStorage("RES-101", 5);
            _bagEvents.Clear();
            _storageEvents.Clear();
            LogAssert.Expect(LogType.Warning, new Regex("bag cannot fit"));

            _requests.Send(new TransferItemRequest
            {
                Direction = TransferDirection.StorageToBag,
                ItemId = "RES-101",
                Amount = 1
            });

            Assert.That(_service.Storage.GetCount("RES-101"), Is.EqualTo(5));
            Assert.That(_service.LocalBag.GetCount("RES-101"), Is.EqualTo(0));
            Assert.That(_bagEvents, Is.Empty);
            Assert.That(_storageEvents, Is.Empty);
        }

        [TestCase(TransferDirection.BagToStorage, 2, 4)]
        [TestCase(TransferDirection.StorageToBag, 4, 2)]
        public void TransferRequest_DuringTripIsRejectedAndWorksAfterReturn(
            TransferDirection direction, int expectedBag, int expectedStorage)
        {
            _service.Dispose();
            _service = null;
            Services.Register<IRequestChannel>(_requests);
            Services.Register<INetSession>(_session);
            Services.Register(_save);
            var day = new TestDayCycle { IsTripActive = true };
            Services.Register<IDayCycle>(day);
            var module = new InventoryModule();
            LogAssert.Expect(LogType.Warning, new Regex("no InventoryConfig assigned"));
            module.Install();
            try
            {
                var player = new PlayerId(2);
                _session.RaisePlayerJoined(player);
                var inventory = Services.Get<IInventoryAuthority>();
                Assert.That(inventory.TryAddToBag(player, "RES-101", 3), Is.True);
                Assert.That(inventory.TryAddToStorage("RES-101", 3), Is.True);
                Assert.That(inventory.TryGetBag(player, out var bag), Is.True);
                _bagEvents.Clear();
                _storageEvents.Clear();
                var request = new TransferItemRequest { Direction = direction, ItemId = "RES-101", Amount = 1 };

                LogAssert.Expect(LogType.Warning, new Regex("during an active trip"));
                _requests.Deliver(player, request);

                Assert.That(bag.GetCount("RES-101"), Is.EqualTo(3));
                Assert.That(inventory.Storage.GetCount("RES-101"), Is.EqualTo(3));
                Assert.That(_bagEvents, Is.Empty);
                Assert.That(_storageEvents, Is.Empty);

                day.IsTripActive = false;
                _requests.Deliver(player, request);

                Assert.That(bag.GetCount("RES-101"), Is.EqualTo(expectedBag));
                Assert.That(inventory.Storage.GetCount("RES-101"), Is.EqualTo(expectedStorage));
            }
            finally
            {
                module.Uninstall();
            }
        }

        [Test]
        public void BagsAreIsolatedPerPlayerWhileStorageIsShared()
        {
            var player2 = new PlayerId(2);

            _service.TryAddToBag(PlayerId.Local, "RES-101", 3);
            _service.TryAddToBag(player2, "RES-103", 4);
            _requests.Deliver(player2, new TransferItemRequest
            {
                Direction = TransferDirection.BagToStorage,
                ItemId = "RES-103",
                Amount = 2
            });

            Assert.That(_service.TryGetBag(player2, out var bag2), Is.True);
            Assert.That(_service.LocalBag.GetCount("RES-101"), Is.EqualTo(3));
            Assert.That(_service.LocalBag.GetCount("RES-103"), Is.EqualTo(0));
            Assert.That(bag2.GetCount("RES-103"), Is.EqualTo(2));
            Assert.That(_service.Storage.GetCount("RES-103"), Is.EqualTo(2));
        }

        [Test]
        public void ApplySyncedBag_PublishesItemDeltas_AndRestoreBagPublishesZeroDelta()
        {
            var client = new PlayerId(7);
            _service.RestoreBag(client, new[] { new ItemStack("RES-101", 3) }, 80, 3);

            Assert.That(_bagEvents, Has.Count.EqualTo(1));
            Assert.That(_bagEvents[0].Player, Is.EqualTo(client));
            Assert.That(_bagEvents[0].Delta, Is.EqualTo(0));

            _bagEvents.Clear();
            _service.ApplySyncedBag(client, new[]
            {
                new ItemStack("RES-101", 5),
                new ItemStack("RES-103", 1)
            }, 80, 7);

            Assert.That(_bagEvents, Has.Count.EqualTo(2));
            Assert.That(_bagEvents[0].ItemId, Is.EqualTo("RES-101"));
            Assert.That(_bagEvents[0].Delta, Is.EqualTo(2));
            Assert.That(_bagEvents[0].NewAmount, Is.EqualTo(5));
            Assert.That(_bagEvents[1].ItemId, Is.EqualTo("RES-103"));
            Assert.That(_bagEvents[1].Delta, Is.EqualTo(1));
            Assert.That(_bagEvents[1].NewAmount, Is.EqualTo(1));
        }

        [Test]
        public void SaveAndReopenWorld_RestoresStorageAndCapacityAndResetsBagsEmpty()
        {
            _worlds.TryCreate("Ember", 1, out _);
            _service.SetBagCapacity(100);
            _service.TryAddToStorage("RES-101", 12);
            _service.TryAddToStorage("RES-103", 4);
            _service.TryAddToBag(PlayerId.Local, "RES-101", 5);
            _worlds.SaveCurrent();
            _service.Dispose();

            var save = new SaveService(_store);
            var worlds = new WorldLibrary(_store, save, () => _session);
            _service = new InventoryService(_requests, () => _session, save, _volumes, 80, 0);
            worlds.TryOpen("Ember", out _);

            Assert.That(_service.Storage.GetCount("RES-101"), Is.EqualTo(12));
            Assert.That(_service.Storage.GetCount("RES-103"), Is.EqualTo(4));
            Assert.That(_service.Storage.UsedVolume, Is.EqualTo(20));
            Assert.That(_service.BagCapacity, Is.EqualTo(100));
            Assert.That(_service.LocalBag.Capacity, Is.EqualTo(100));
            Assert.That(_service.LocalBag.Items, Is.Empty);
            Assert.That(_service.LocalBag.UsedVolume, Is.EqualTo(0));
        }

        [Test]
        public void OpenWorld_WhenSavedStorageHasAnOldItemId_PreservesSavedStacks()
        {
            Assert.That(_worlds.TryCreate("Legacy", 1, out _), Is.True);
            _save.Set(InventorySaveData.Key, new InventorySaveData
            {
                storageItems = new List<SavedItemStack>
                {
                    new() { itemId = "RES-999", amount = 2 },
                    new() { itemId = "RES-103", amount = 3 }
                }
            });
            _save.Save();
            _service.TryAddToStorage("RES-101", 1);

            Assert.That(_worlds.TryOpen("Legacy", out _), Is.True);
            Assert.That(_service.Storage.GetCount("RES-999"), Is.EqualTo(2));
            Assert.That(_service.Storage.GetCount("RES-103"), Is.EqualTo(3));
            Assert.That(_service.Storage.GetCount("RES-101"), Is.Zero);
            Assert.That(_service.Storage.UsedVolume, Is.EqualTo(6));
        }

        [Test]
        public void DevCheatAddItem_OnHost_AddsItemToSenderBag()
        {
            EventBus<DevCheatEvent>.Publish(new DevCheatEvent(PlayerId.Local, new DevCheatRequest
            {
                Cheat = DevCheat.AddItem,
                ItemId = "CON-101",
                Amount = 2
            }));

            Assert.That(_service.LocalBag.GetCount("CON-101"), Is.EqualTo(2));
            Assert.That(_service.LocalBag.UsedVolume, Is.EqualTo(4));
        }

        [Test]
        public void InventoryModule_InstallAndUninstall_RegistersAllSharedContracts()
        {
            _service.Dispose();
            _service = null;

            Services.Register<IRequestChannel>(_requests);
            Services.Register<INetSession>(_session);
            Services.Register(_save);

            var module = new InventoryModule();
            LogAssert.Expect(LogType.Warning, new Regex("no InventoryConfig assigned"));
            module.Install();

            Assert.That(Services.TryGet<IInventory>(out var inv), Is.True);
            Assert.That(Services.TryGet<IInventoryAuthority>(out var auth), Is.True);
            Assert.That(Services.TryGet<ISyncedInventory>(out var synced), Is.True);
            Assert.That(inv, Is.SameAs(auth));
            Assert.That(inv, Is.SameAs(synced));

            module.Uninstall();

            Assert.That(Services.TryGet<IInventory>(out _), Is.False);
            Assert.That(Services.TryGet<IInventoryAuthority>(out _), Is.False);
            Assert.That(Services.TryGet<ISyncedInventory>(out _), Is.False);
        }

        [Test]
        public void SessionSwitch_FromHostToClientWithSamePlayerId_ClearsOldStateAndLocalBagIsNullUntilSynced()
        {
            _service.SetBagCapacity(100);
            _service.TryAddToBag(PlayerId.Local, "RES-101", 5);
            _service.TryAddToStorage("RES-103", 3);

            var clientSession = new TestSession { IsHost = false, LocalPlayer = PlayerId.Local };
            clientSession.SetPlayers(PlayerId.Local);
            _session = clientSession;

            Assert.That(_service.LocalBag, Is.Null);
            Assert.That(_service.TryGetBag(PlayerId.Local, out _), Is.False);
            Assert.That(_service.Storage.Items, Is.Empty);
            Assert.That(_service.Storage.UsedVolume, Is.EqualTo(0));
            Assert.That(_service.BagCapacity, Is.EqualTo(80));
        }

        [Test]
        public void PlayerJoinedAndLeft_OnHost_TracksBagsAndIncludesJoinedPlayerInCapacityUpgrade()
        {
            var player2 = new PlayerId(2);
            Assert.That(_service.TryGetBag(player2, out _), Is.False);

            _session.RaisePlayerJoined(player2);

            Assert.That(_service.TryGetBag(player2, out var bag2), Is.True);
            Assert.That(bag2.Capacity, Is.EqualTo(80));

            _bagEvents.Clear();
            Assert.That(_service.SetBagCapacity(126), Is.True);

            Assert.That(bag2.Capacity, Is.EqualTo(126));
            Assert.That(_bagEvents.Exists(e => e.Player == player2 && e.Delta == 0), Is.True);

            _session.RaisePlayerLeft(player2);

            Assert.That(_service.TryGetBag(player2, out _), Is.False);
        }

        [Test]
        public void WorldOpened_PrunesStalePlayersNotInCurrentSession()
        {
            var stalePlayer = new PlayerId(99);
            _service.TryAddToBag(stalePlayer, "RES-101", 2);
            Assert.That(_service.TryGetBag(stalePlayer, out _), Is.True);

            _worlds.TryCreate("FreshWorld", 1, out _);

            Assert.That(_service.TryGetBag(stalePlayer, out _), Is.False);
            Assert.That(_service.LocalBag, Is.Not.Null);
            Assert.That(_service.LocalBag.Items, Is.Empty);
        }

        [Test]
        public void ApplySyncedBagAndRestoreBag_UpdateBagCapacityOnClient()
        {
            var clientSession = new TestSession { IsHost = false, LocalPlayer = new PlayerId(3) };
            clientSession.SetPlayers(new PlayerId(3));
            _session = clientSession;

            _service.RestoreBag(clientSession.LocalPlayer, new[] { new ItemStack("RES-101", 1) }, 100, 1);
            Assert.That(_service.BagCapacity, Is.EqualTo(100));
            Assert.That(_service.LocalBag.Capacity, Is.EqualTo(100));

            _service.ApplySyncedBag(clientSession.LocalPlayer, new[] { new ItemStack("RES-101", 2) }, 126, 2);
            Assert.That(_service.BagCapacity, Is.EqualTo(126));
            Assert.That(_service.LocalBag.Capacity, Is.EqualTo(126));
        }

        [Test]
        public void ApplySyncedInventory_IdenticalStateDoesNotNotifyButCapacityChangeDoes()
        {
            var stacks = new[] { new ItemStack("RES-103", 2) };
            _service.RestoreBag(PlayerId.Local, stacks, 80, 4);
            _service.RestoreStorage(stacks, 80, 4);
            _bagEvents.Clear();
            _storageEvents.Clear();
            var bagChanges = 0;
            var storageChanges = 0;
            _service.LocalBag.Changed += () => bagChanges++;
            _service.Storage.Changed += () => storageChanges++;

            _service.ApplySyncedBag(PlayerId.Local, stacks, 80, 0);
            _service.ApplySyncedStorage(stacks, 80, int.MaxValue);

            Assert.That(_bagEvents, Is.Empty);
            Assert.That(_storageEvents, Is.Empty);
            Assert.That(bagChanges, Is.Zero);
            Assert.That(storageChanges, Is.Zero);
            Assert.That(_service.LocalBag.UsedVolume, Is.EqualTo(4));
            Assert.That(_service.Storage.UsedVolume, Is.EqualTo(4));

            _service.ApplySyncedBag(PlayerId.Local, stacks, 100, 4);
            _service.ApplySyncedStorage(stacks, 100, 4);

            Assert.That(_bagEvents, Has.Count.EqualTo(1));
            Assert.That(_bagEvents[0].Delta, Is.Zero);
            Assert.That(_storageEvents, Has.Count.EqualTo(1));
            Assert.That(_storageEvents[0].Delta, Is.Zero);
            Assert.That(bagChanges, Is.EqualTo(1));
            Assert.That(storageChanges, Is.EqualTo(1));
        }

        [Test]
        public void RestoreBag_UsesStackVolumeWhenSnapshotUnderreportsUsage()
        {
            _service.RestoreBag(PlayerId.Local, new[] { new ItemStack("RES-103", 40) }, 80, 0);

            Assert.That(_service.LocalBag.UsedVolume, Is.EqualTo(80));
            Assert.That(_service.TryAddToBag(PlayerId.Local, "RES-101", 1), Is.False);
        }

        [TestCase(0, "RES-101", 1)]
        [TestCase(-1, "RES-101", 1)]
        [TestCase(80, "RES-103", 41)]
        [TestCase(126, "CLU-101", 1)]
        [TestCase(126, "RES-999", 1)]
        public void BagSnapshots_WhenRejected_KeepExistingBagAndSkipNewPlayer(
            int capacity, string itemId, int amount)
        {
            _service.RestoreBag(PlayerId.Local, new[] { new ItemStack("RES-101", 3) }, 100, 3);
            _bagEvents.Clear();
            var changes = 0;
            _service.LocalBag.Changed += () => changes++;
            var otherPlayer = new PlayerId(9);
            var snapshot = new[] { new ItemStack(itemId, amount) };

            _service.ApplySyncedBag(PlayerId.Local, snapshot, capacity, 0);
            _service.ApplySyncedBag(otherPlayer, snapshot, capacity, 0);
            _service.RestoreBag(PlayerId.Local, snapshot, capacity, 0);
            _service.RestoreBag(otherPlayer, snapshot, capacity, 0);

            Assert.That(_service.BagCapacity, Is.EqualTo(100));
            Assert.That(_service.LocalBag.Capacity, Is.EqualTo(100));
            Assert.That(_service.LocalBag.UsedVolume, Is.EqualTo(3));
            Assert.That(_service.LocalBag.GetCount("RES-101"), Is.EqualTo(3));
            Assert.That(_service.TryGetBag(otherPlayer, out _), Is.False);
            Assert.That(changes, Is.Zero);
            Assert.That(_bagEvents, Is.Empty);
        }

        [Test]
        public void StorageSnapshots_WhenRejected_KeepContentsAndDoNotNotify()
        {
            _service.TryAddToStorage("RES-101", 3);
            _storageEvents.Clear();
            var changes = 0;
            _service.Storage.Changed += () => changes++;
            var snapshot = new[] { new ItemStack("RES-999", 1) };

            _service.ApplySyncedStorage(snapshot, 0, 0);
            _service.RestoreStorage(snapshot, 0, 0);

            Assert.That(_service.Storage.GetCount("RES-101"), Is.EqualTo(3));
            Assert.That(_service.Storage.GetCount("RES-999"), Is.Zero);
            Assert.That(_storageEvents, Is.Empty);
            Assert.That(changes, Is.Zero);
        }

        [Test]
        public void PlayerLeft_OnClient_RemovesSyncedPeerBagAndNotifiesListeners()
        {
            var peer = new PlayerId(5);
            var clientSession = new TestSession { IsHost = false, LocalPlayer = new PlayerId(3) };
            clientSession.SetPlayers(new PlayerId(3), peer);
            _session = clientSession;

            _service.RestoreBag(peer, new[] { new ItemStack("RES-101", 1) }, 80, 1);
            Assert.That(_service.TryGetBag(peer, out _), Is.True);
            _bagEvents.Clear();

            clientSession.RaisePlayerLeft(peer);

            Assert.That(_service.TryGetBag(peer, out _), Is.False);
            Assert.That(_bagEvents, Has.Count.EqualTo(1));
            Assert.That(_bagEvents[0].Player, Is.EqualTo(peer));
            Assert.That(_bagEvents[0].Delta, Is.Zero);
        }
    }
}
