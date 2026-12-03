using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Inventory;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Inventory;
using Novent.Gameplay.Worlds;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Novent.Tests.Gameplay.Inventory
{
    public class ToolBeltServiceTests
    {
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

        private readonly List<ToolBeltChangedEvent> _beltEvents = new();
        private readonly List<ActiveToolSlotChangedEvent> _activeEvents = new();
        private RequestChannel _requests;
        private TestSession _session;
        private MemorySaveStore _store;
        private SaveService _save;
        private WorldLibrary _worlds;
        private ToolCatalogTable _catalog;
        private bool _canModifyEquipment;
        private ToolBeltService _service;

        [SetUp]
        public void SetUp()
        {
            _beltEvents.Clear();
            _activeEvents.Clear();
            _requests = new RequestChannel(() => _session.LocalPlayer);
            _session = new TestSession();
            _store = new MemorySaveStore();
            _save = new SaveService(_store);
            _worlds = new WorldLibrary(_store, _save, () => _session);
            _catalog = ToolCatalogTable.CreateDefault();
            _canModifyEquipment = true;
            _service = new ToolBeltService(
                _requests,
                () => _session,
                _save,
                _catalog,
                ToolBeltService.DefaultSlotCount,
                () => _canModifyEquipment);

            EventBus<ToolBeltChangedEvent>.Subscribe(_beltEvents.Add);
            EventBus<ActiveToolSlotChangedEvent>.Subscribe(_activeEvents.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _service?.Dispose();
            EventBusRegistry.ClearAll();
            Services.Reset();
        }

        [Test]
        public void LocalBelt_StartsWithConfigSlotCountAndStarterToolsOnHost()
        {
            Assert.That(_service.SlotCount, Is.EqualTo(3));
            Assert.That(_service.LocalBelt, Is.Not.Null);
            Assert.That(_service.LocalBelt.SlotCount, Is.EqualTo(3));
            Assert.That(_service.LocalBelt.GetToolAt(0), Is.EqualTo("TOL-101"));
            Assert.That(_service.LocalBelt.GetToolAt(1), Is.EqualTo("TOL-102"));
            Assert.That(_service.LocalBelt.GetToolAt(2), Is.EqualTo(string.Empty));
            Assert.That(_service.LocalBelt.ActiveSlotIndex, Is.EqualTo(0));
            Assert.That(_service.LocalBelt.ActiveToolId, Is.EqualTo("TOL-101"));
        }

        [Test]
        public void Requests_EquipUnequipSelect_OnHost_UpdateBeltAndPublishEvents()
        {
            _requests.Send(new EquipToolRequest { SlotIndex = 2, ToolId = "TOL-103" });

            Assert.That(_service.LocalBelt.GetToolAt(2), Is.EqualTo("TOL-103"));
            Assert.That(_beltEvents, Has.Count.EqualTo(1));
            Assert.That(_beltEvents[0].SlotCount, Is.EqualTo(3));
            Assert.That(_activeEvents, Is.Empty);

            _requests.Send(new SelectToolSlotRequest { SlotIndex = 2 });

            Assert.That(_service.LocalBelt.ActiveSlotIndex, Is.EqualTo(2));
            Assert.That(_service.LocalBelt.ActiveToolId, Is.EqualTo("TOL-103"));
            Assert.That(_activeEvents, Has.Count.EqualTo(1));
            Assert.That(_activeEvents[0].PreviousSlotIndex, Is.EqualTo(0));
            Assert.That(_activeEvents[0].CurrentSlotIndex, Is.EqualTo(2));
            Assert.That(_activeEvents[0].PreviousToolId, Is.EqualTo("TOL-101"));
            Assert.That(_activeEvents[0].CurrentToolId, Is.EqualTo("TOL-103"));

            _requests.Send(new UnequipToolRequest { SlotIndex = 2 });

            Assert.That(_service.LocalBelt.GetToolAt(2), Is.EqualTo(string.Empty));
            Assert.That(_service.LocalBelt.ActiveSlotIndex, Is.EqualTo(2));
            Assert.That(_service.LocalBelt.ActiveToolId, Is.EqualTo(string.Empty));
            Assert.That(_beltEvents, Has.Count.EqualTo(2));
            Assert.That(_activeEvents, Has.Count.EqualTo(2));
            Assert.That(_activeEvents[1].PreviousToolId, Is.EqualTo("TOL-103"));
            Assert.That(_activeEvents[1].CurrentToolId, Is.EqualTo(string.Empty));
        }

        [Test]
        public void Equip_DuplicateTool_MovesToTargetSlotAndUpdatesActiveEventWhenAffected()
        {
            _requests.Send(new EquipToolRequest { SlotIndex = 2, ToolId = "TOL-101" });

            Assert.That(_service.LocalBelt.GetToolAt(0), Is.EqualTo(string.Empty));
            Assert.That(_service.LocalBelt.GetToolAt(2), Is.EqualTo("TOL-101"));
            Assert.That(_beltEvents, Has.Count.EqualTo(1));
            Assert.That(_activeEvents, Has.Count.EqualTo(1));
            Assert.That(_activeEvents[0].PreviousToolId, Is.EqualTo("TOL-101"));
            Assert.That(_activeEvents[0].CurrentToolId, Is.EqualTo(string.Empty));
        }

        [Test]
        public void SelectSlot_EmptySlot_UpdatesActiveToolToEmptyAndPublishesEvent()
        {
            _requests.Send(new SelectToolSlotRequest { SlotIndex = 2 });

            Assert.That(_service.LocalBelt.ActiveSlotIndex, Is.EqualTo(2));
            Assert.That(_service.LocalBelt.ActiveToolId, Is.EqualTo(string.Empty));
            Assert.That(_activeEvents, Has.Count.EqualTo(1));
            Assert.That(_activeEvents[0].CurrentSlotIndex, Is.EqualTo(2));
            Assert.That(_activeEvents[0].CurrentToolId, Is.EqualTo(string.Empty));
        }

        [Test]
        public void EquipAndUnequip_WhenModifyDisallowedDuringTrip_RejectedWhileSelectStillWorks()
        {
            _canModifyEquipment = false;
            LogAssert.Expect(LogType.Warning, new Regex("rejected EquipToolRequest"));
            LogAssert.Expect(LogType.Warning, new Regex("rejected UnequipToolRequest"));

            _requests.Send(new EquipToolRequest { SlotIndex = 2, ToolId = "TOL-103" });
            _requests.Send(new UnequipToolRequest { SlotIndex = 0 });
            _requests.Send(new SelectToolSlotRequest { SlotIndex = 1 });

            Assert.That(_service.LocalBelt.GetToolAt(2), Is.EqualTo(string.Empty));
            Assert.That(_service.LocalBelt.GetToolAt(0), Is.EqualTo("TOL-101"));
            Assert.That(_service.LocalBelt.ActiveSlotIndex, Is.EqualTo(1));
            Assert.That(_beltEvents, Is.Empty);
            Assert.That(_activeEvents, Has.Count.EqualTo(1));
        }

        [Test]
        public void ClientSession_RejectsAuthorityMutations()
        {
            _session = new TestSession { IsHost = false, LocalPlayer = PlayerId.Local };

            Assert.That(_service.LocalBelt, Is.Null);
            Assert.That(_service.TryEquipTool(PlayerId.Local, 2, "TOL-103"), Is.False);
            Assert.That(_service.TryUnequipTool(PlayerId.Local, 0), Is.False);
            Assert.That(_service.TrySelectSlot(PlayerId.Local, 1), Is.False);
            Assert.That(_service.SetSlotCount(4), Is.False);

            _requests.Send(new EquipToolRequest { SlotIndex = 2, ToolId = "TOL-103" });
            _requests.Send(new SelectToolSlotRequest { SlotIndex = 1 });

            Assert.That(_beltEvents, Is.Empty);
            Assert.That(_activeEvents, Is.Empty);
        }

        [Test]
        public void SetSlotCount_OnHost_UpdatesAllPlayersAndClampsActiveSlotOnShrink()
        {
            var player2 = new PlayerId(2);
            _session.RaisePlayerJoined(player2);

            Assert.That(_service.SetSlotCount(5), Is.True);
            _requests.Deliver(player2, new EquipToolRequest { SlotIndex = 4, ToolId = "TOL-104" });
            _requests.Deliver(player2, new SelectToolSlotRequest { SlotIndex = 4 });

            _beltEvents.Clear();
            _activeEvents.Clear();
            Assert.That(_service.SetSlotCount(3), Is.True);

            Assert.That(_service.SlotCount, Is.EqualTo(3));
            Assert.That(_service.LocalBelt.SlotCount, Is.EqualTo(3));
            Assert.That(_service.TryGetBelt(player2, out var belt2), Is.True);
            Assert.That(belt2.SlotCount, Is.EqualTo(3));
            Assert.That(belt2.ActiveSlotIndex, Is.EqualTo(2));
            Assert.That(_beltEvents, Has.Count.EqualTo(2));
            Assert.That(_activeEvents, Has.Count.EqualTo(1));
            Assert.That(_activeEvents[0].Player, Is.EqualTo(player2));
            Assert.That(_activeEvents[0].PreviousSlotIndex, Is.EqualTo(4));
            Assert.That(_activeEvents[0].CurrentSlotIndex, Is.EqualTo(2));
        }

        [Test]
        public void SyncedToolBelt_ApplySyncedBeltAndRestoreBelt_UpdateClientAndPublishEvents()
        {
            var clientSession = new TestSession { IsHost = false, LocalPlayer = new PlayerId(3) };
            clientSession.SetPlayers(new PlayerId(3));
            _session = clientSession;

            _service.RestoreBelt(clientSession.LocalPlayer, new[] { "TOL-101", "TOL-102", "", "" }, 1);

            Assert.That(_service.SlotCount, Is.EqualTo(4));
            Assert.That(_service.LocalBelt.SlotCount, Is.EqualTo(4));
            Assert.That(_service.LocalBelt.ActiveSlotIndex, Is.EqualTo(1));
            Assert.That(_service.LocalBelt.ActiveToolId, Is.EqualTo("TOL-102"));
            Assert.That(_beltEvents, Has.Count.EqualTo(1));
            Assert.That(_activeEvents, Has.Count.EqualTo(1));
            Assert.That(_activeEvents[0].PreviousSlotIndex, Is.EqualTo(-1));
            Assert.That(_activeEvents[0].PreviousToolId, Is.EqualTo(string.Empty));
            Assert.That(_activeEvents[0].CurrentSlotIndex, Is.EqualTo(1));
            Assert.That(_activeEvents[0].CurrentToolId, Is.EqualTo("TOL-102"));

            _beltEvents.Clear();
            _activeEvents.Clear();

            _service.ApplySyncedBelt(clientSession.LocalPlayer, new[] { "TOL-101", "TOL-102", "TOL-104", "" }, 2);

            Assert.That(_service.LocalBelt.GetToolAt(2), Is.EqualTo("TOL-104"));
            Assert.That(_service.LocalBelt.ActiveSlotIndex, Is.EqualTo(2));
            Assert.That(_service.LocalBelt.ActiveToolId, Is.EqualTo("TOL-104"));
            Assert.That(_beltEvents, Has.Count.EqualTo(1));
            Assert.That(_activeEvents, Has.Count.EqualTo(1));
            Assert.That(_activeEvents[0].PreviousSlotIndex, Is.EqualTo(1));
            Assert.That(_activeEvents[0].CurrentSlotIndex, Is.EqualTo(2));
            Assert.That(_activeEvents[0].PreviousToolId, Is.EqualTo("TOL-102"));
            Assert.That(_activeEvents[0].CurrentToolId, Is.EqualTo("TOL-104"));
        }

        [Test]
        public void ApplySyncedBelt_IdenticalStateDoesNotNotifyListeners()
        {
            var slots = new[] { "TOL-101", "TOL-102", string.Empty };
            _service.RestoreBelt(PlayerId.Local, slots, 1);
            _beltEvents.Clear();
            _activeEvents.Clear();
            var changes = 0;
            _service.LocalBelt.Changed += () => changes++;

            _service.ApplySyncedBelt(PlayerId.Local, slots, 1);

            Assert.That(_beltEvents, Is.Empty);
            Assert.That(_activeEvents, Is.Empty);
            Assert.That(changes, Is.Zero);
        }

        [Test]
        public void SaveAndReload_PersistsToolBeltSlotCountAndHandlesMissingKey()
        {
            _worlds.TryCreate("Ember", 1, out _);
            _service.SetSlotCount(4);
            _worlds.SaveCurrent();
            _service.Dispose();

            var save = new SaveService(_store);
            var worlds = new WorldLibrary(_store, save, () => _session);
            _service = new ToolBeltService(_requests, () => _session, save, _catalog, ToolBeltService.DefaultSlotCount);
            worlds.TryOpen("Ember", out _);

            Assert.That(_service.SlotCount, Is.EqualTo(4));
            Assert.That(_service.LocalBelt.SlotCount, Is.EqualTo(4));
            Assert.That(_service.LocalBelt.GetToolAt(0), Is.EqualTo("TOL-101"));
            Assert.That(_service.LocalBelt.GetToolAt(1), Is.EqualTo("TOL-102"));
            Assert.That(_service.LocalBelt.GetToolAt(3), Is.EqualTo(string.Empty));

            // Simulate an older save without the toolBelt section.
            save.Remove(ToolBeltSaveData.Key);
            save.Save();
            worlds.TryOpen("Ember", out _);

            Assert.That(_service.SlotCount, Is.EqualTo(3));
            Assert.That(_service.LocalBelt.SlotCount, Is.EqualTo(3));
        }

        [Test]
        public void PlayerJoinedAndLeft_CreatesAndRemovesPlayerBelts()
        {
            var player2 = new PlayerId(2);
            Assert.That(_service.TryGetBelt(player2, out _), Is.False);

            _session.RaisePlayerJoined(player2);

            Assert.That(_service.TryGetBelt(player2, out var belt2), Is.True);
            Assert.That(belt2.SlotCount, Is.EqualTo(3));

            _session.RaisePlayerLeft(player2);

            Assert.That(_service.TryGetBelt(player2, out _), Is.False);
        }

        [Test]
        public void InventoryModule_InstallAndUninstall_RegistersAndCleansUpToolBeltServices()
        {
            _service.Dispose();
            _service = null;

            Services.Register<IRequestChannel>(_requests);
            Services.Register<INetSession>(_session);
            Services.Register(_save);

            var module = new InventoryModule();
            LogAssert.Expect(LogType.Warning, new Regex("no InventoryConfig assigned"));
            module.Install();

            Assert.That(Services.TryGet<IToolBelt>(out var belt), Is.True);
            Assert.That(Services.TryGet<IToolBeltAuthority>(out var auth), Is.True);
            Assert.That(Services.TryGet<ISyncedToolBelt>(out var synced), Is.True);
            Assert.That(belt, Is.SameAs(auth));
            Assert.That(belt, Is.SameAs(synced));

            module.Uninstall();

            Assert.That(Services.TryGet<IToolBelt>(out _), Is.False);
            Assert.That(Services.TryGet<IToolBeltAuthority>(out _), Is.False);
            Assert.That(Services.TryGet<ISyncedToolBelt>(out _), Is.False);
        }

        [Test]
        public void RestoreBelt_WhenOverwritingExistingBelt_ReportsPreviousActiveSlotAndTool()
        {
            _requests.Send(new EquipToolRequest { SlotIndex = 2, ToolId = "TOL-103" });
            _requests.Send(new SelectToolSlotRequest { SlotIndex = 2 });
            _beltEvents.Clear();
            _activeEvents.Clear();

            _service.RestoreBelt(PlayerId.Local, new[] { "TOL-101", "TOL-102", string.Empty }, 0);

            Assert.That(_beltEvents, Has.Count.EqualTo(1));
            Assert.That(_activeEvents, Has.Count.EqualTo(1));
            Assert.That(_activeEvents[0].PreviousSlotIndex, Is.EqualTo(2));
            Assert.That(_activeEvents[0].PreviousToolId, Is.EqualTo("TOL-103"));
            Assert.That(_activeEvents[0].CurrentSlotIndex, Is.EqualTo(0));
            Assert.That(_activeEvents[0].CurrentToolId, Is.EqualTo("TOL-101"));
        }

        [Test]
        public void PlayerLeft_OnClient_RemovesSyncedPeerBelt()
        {
            var peer = new PlayerId(5);
            var clientSession = new TestSession { IsHost = false, LocalPlayer = new PlayerId(3) };
            clientSession.SetPlayers(new PlayerId(3), peer);
            _session = clientSession;

            _service.RestoreBelt(peer, new[] { "TOL-101", "TOL-102", string.Empty }, 0);
            Assert.That(_service.TryGetBelt(peer, out _), Is.True);

            clientSession.RaisePlayerLeft(peer);

            Assert.That(_service.TryGetBelt(peer, out _), Is.False);
        }

        [Test]
        public void InventoryConfig_WithEmptyTools_DoesNotAcceptDefaultTools()
        {
            var config = ScriptableObject.CreateInstance<InventoryConfig>();
            try
            {
                var serialized = new UnityEditor.SerializedObject(config);
                serialized.FindProperty("_tools").ClearArray();
                serialized.FindProperty("_starterTools").ClearArray();
                serialized.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(config.IsValidTool("TOL-101"), Is.False);
                Assert.That(config.StarterToolIds, Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }
    }
}
