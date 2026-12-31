using System;
using System.Collections.Generic;
using System.Linq;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Creatures;
using Novent.Gameplay.DayCycle;
using Novent.Gameplay.Equipment;
using Novent.Gameplay.Expedition;
using Novent.Gameplay.Gear;
using Novent.Gameplay.Hazards;
using Novent.Gameplay.Interaction;
using Novent.Gameplay.Map;
using Novent.Gameplay.Map.Scenes;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Station;
using Novent.Gameplay.Storage;
using Novent.Gameplay.Story;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Map
{
    /// <summary>The map among the real modules of a trip, installed the way the game installs them.</summary>
    public sealed class TripModulesTests
    {
        private ModuleInstaller _installer;
        private Controls _controls;

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAll();
            Services.Reset();
            _controls = new Controls();
            Services.Register<ISimulation>(new Novent.Gameplay.Simulation.Simulation());
            Services.Register<IPlayerCommands>(_controls);
            Services.Register<INetSession>(new OfflineSession(1));
            Services.Register<IRequestChannel>(new RequestChannel(() => PlayerId.Local));
            Services.Register(new SaveService(new MemorySaveStore()));
            Services.Register<IContentDatabase>(MapTestContent.Database);
            Services.Register<IContentFiles>(MapTestContent.Files());

            _installer = new ModuleInstaller();
            _installer.Install(new IGameModule[]
            {
                new MapModule(), new CreaturesModule(), new GearModule(), new HazardsModule(), new PlayerModule(),
                new ExpeditionModule(), new InteractionModule(), new EquipmentModule(), new StationModule(),
                new StoryModule(), new StorageModule(), new DayCycleModule()
            });
            ((StationService)Services.Get<IStation>()).Restore(
                new StationSaveData { RepairedRooms = new List<string> { GameIds.RoomMooring } });
        }

        [TearDown]
        public void TearDown()
        {
            _installer.UninstallAll();
            Services.Reset();
            EventBusRegistry.ClearAll();
        }

        [Test]
        public void StartTrip_FirstTrip_EveryModuleReadsTheBelt()
        {
            StartTrip();

            MapScene belt = Map.Current;
            Assert.That(belt.Id, Is.EqualTo(SceneIds.Belt));
            Assert.That(Flyer.Position, Is.EqualTo(belt.Spawn));
            Assert.That(Services.Get<IHazards>().Active.Count, Is.EqualTo(belt.Hazards.Count));
            Assert.That(Services.Get<ICreatures>().Active.Count, Is.EqualTo(belt.Creatures.Sum(site => site.Count)));
            Assert.That(Services.Get<ICreatures>().Boss, Is.Null);
        }

        [Test]
        public void HoldInteract_AtPortal_TakesEveryoneIntoCinder()
        {
            StartTrip();
            EnterCinder();

            Assert.That(Map.Current.Id, Is.EqualTo(SceneIds.Cinder));
            Assert.That((Flyer.Position - Map.Current.Spawn).magnitude, Is.LessThan(1f));
            Assert.That(Services.Get<IHazards>().Active.Count, Is.EqualTo(Map.Current.Hazards.Count));
            Assert.That(Services.Get<ICreatures>().Boss, Is.Not.Null);
            Assert.That(
                Services.Get<IRescuePods>().All.Select(pod => pod.Id),
                Is.EquivalentTo(new[] { GameIds.PodIngrid, GameIds.PodLinh }));
            Assert.That(Map.Current.Beacons.Single(beacon => beacon.Id == "B1").IsKnown, Is.True);
        }

        [Test]
        public void Fly_OutThroughOpenRim_IsCarriedBackIn()
        {
            StartTrip();
            // North of the station's hull, where nothing stands between the flyer and the rim.
            Flyer.Teleport(new Vector2(2f, 60f));
            bool wasGripped = false;
            float farthest = 0f;
            _controls.Command.Move = Vector2.left;
            for (int i = 0; i < 400; i++)
            {
                Step(1);
                wasGripped |= Map.RimInputFactor < 1f;
                farthest = Mathf.Min(farthest, Flyer.Position.x);
            }

            _controls.Command.Move = Vector2.zero;
            Step(150);

            Assert.That(wasGripped, Is.True);
            Assert.That(Flyer.Position.x, Is.GreaterThan(farthest + 1f));
            Assert.That(Map.RimInputFactor, Is.EqualTo(1f));
        }

        [Test]
        public void HoldInteract_AtContainer_SpillsItsLootAsDrops()
        {
            StartTrip();
            EnterCinder();
            Map.TryFindNode("BOX-C3", out MapNode box);
            Flyer.Teleport(box.Position);
            Step(1);
            HoldInteract(400);

            Assert.That(box.IsDone, Is.True);
            Assert.That(
                Services.Get<IGear>().Drops.Select(drop => drop.Item.ItemId),
                Is.EquivalentTo(box.Loot.Select(item => item.ItemId)));
            Assert.That(box.Loot.Select(item => item.ItemId), Has.Member("BPR-111"));
        }

        [Test]
        public void EndTrip_Abandoned_LeavesNoMapAndNextTripStarts()
        {
            StartTrip();
            EnterCinder();
            Requests.Send(new EndTripRequest { Outcome = TripOutcome.Abandoned });
            Step(1);

            Assert.That(Services.Get<IExpedition>().Current, Is.Null);
            Assert.That(Map.Current, Is.Null);

            Requests.Send(new StartTripRequest());
            Assert.That(Map.Current, Is.Null, "an empty tank cannot depart");
            var oxygen = Services.Get<IStationOxygen>();
            Requests.Send(new PumpOxygenRequest { IsPumping = true });
            Step(Mathf.CeilToInt(oxygen.PumpFullSeconds / Services.Get<ISimulation>().StepSeconds));
            StartTrip();
            Assert.That(Map.Current.Id, Is.EqualTo(SceneIds.Belt));
            Assert.That(Services.Get<IExpedition>().Current.TripIndex, Is.EqualTo(2));
        }

        [Test]
        public void UninstallAll_AfterTrip_LeavesNoSubscriptions()
        {
            StartTrip();
            _installer.UninstallAll();

            Assert.That(Services.TryGet<ITripMap>(out _), Is.False);
            Assert.That(EventBus<BossDefeatedEvent>.SubscriberCount, Is.Zero);
        }

        [Test]
        public void Station_BottleAndCacheRequests_CannotRestoreTheTank()
        {
            StartTrip();
            var cache = Map.Current.Caches[0];
            Requests.Send(new EndTripRequest { Outcome = TripOutcome.Abandoned });
            var storage = Services.Get<IStorageAuthority>();
            storage.Add(GameIds.OxygenBottle, 1);
            var cacheUses = 0;
            EventBus<CacheUsedEvent>.Subscribe(_ => cacheUses++);

            Requests.Send(new UseBottleRequest());
            Requests.Send(new UseCacheRequest { CacheId = cache.Id });

            Assert.That(Services.Get<IStationOxygen>().OxygenOf(PlayerId.Local).Amount, Is.Zero);
            Assert.That(storage.Count(GameIds.OxygenBottle), Is.EqualTo(1));
            Assert.That(cacheUses, Is.Zero);
        }

        private static ITripMap Map => Services.Get<ITripMap>();

        private static IFlyer Flyer => Services.Get<IFlyers>().Local;

        private static IRequestChannel Requests => Services.Get<IRequestChannel>();

        private void StartTrip()
        {
            Requests.Send(new StartTripRequest());
            Assert.That(Services.Get<IExpedition>().Current, Is.Not.Null);
        }

        private void EnterCinder()
        {
            Flyer.Teleport(Map.Current.Portals[0].Area.center);
            Step(1);
            HoldInteract(200);
            Assert.That(Map.Current.Id, Is.EqualTo(SceneIds.Cinder));
        }

        private void HoldInteract(int steps)
        {
            _controls.Command.InteractPressed = true;
            _controls.Command.InteractHeld = true;
            Step(1);
            _controls.Command.InteractPressed = false;
            string scene = Map.Current.Id;
            for (int i = 0; i < steps && Map.Current.Id == scene; i++)
            {
                Step(1);
            }

            _controls.Command.InteractHeld = false;
            Step(1);
        }

        private static void Step(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Services.Get<ISimulation>().StepOnce();
            }
        }

        private sealed class Controls : IPlayerCommands
        {
            public PlayerCommand Command;

            public PlayerCommand Current => Command;

            public void SetOverride(Func<PlayerCommand> source)
            {
            }
        }
    }
}
