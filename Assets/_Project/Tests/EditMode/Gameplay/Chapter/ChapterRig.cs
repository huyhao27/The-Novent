using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Content;
using Novent.Gameplay.DayCycle;
using Novent.Gameplay.Equipment;
using Novent.Gameplay.Expedition;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Workshop;
using Novent.Gameplay.Shop;
using Novent.Gameplay.Station;
using Novent.Gameplay.Storage;
using Novent.Gameplay.Story;
using Novent.Gameplay.Workshop;
using Novent.Tests.Gameplay.Content;

namespace Novent.Tests.Gameplay.Chapter
{
    /// <summary>
    /// The real progression services on the shipped tables, wired like their modules do it. Trips and
    /// trade are played by the test: it decides what was in Cargo and what the port paid.
    /// </summary>
    public sealed class ChapterRig : IDisposable
    {
        private const float StepSeconds = 0.02f;

        private static readonly ContentDatabase s_content = new(ProjectContent.Read("Tables", "*.csv"));
        private static readonly GameText s_texts = new(ProjectContent.Read("Text", "*.csv"));
        private static readonly ContentFiles s_files = new(ProjectContent.Read("Maps", "*.json"));

        private readonly List<IDisposable> _services = new();
        private readonly WaysHome _waysHome;

        /// <param name="save">Null starts a new world.</param>
        public ChapterRig(ChapterSave save = null)
        {
            // One game at a time: the event bus is static.
            EventBusRegistry.ClearAll();
            Requests = new RequestChannel(() => PlayerId.Local);
            Storage = Own(new StorageService(Content));
            Planner = new MaterialPlanner(Content, Storage);
            var facts = new StoryFacts(
                Content, Storage, Planner, () => Station, () => Equipment, () => Day, () => Expedition, () => Gear);
            Story = Own(new StoryService(Content, Requests, facts, () => Session, () => Trade.Session != null));
            Own(new StoryTriggers(Content, Story, facts, () => Session));
            Access = new StationAccess(() => Expedition, () => Trade);
            Station = Own(new StationService(Content, Requests, Storage, Planner, Story, Access));
            Equipment = Own(new EquipmentService(
                Content, Requests, Storage, Planner, Station, Access, Story, FlyerStatsTable.Load(Content, s_files), () => Session));
            Workshop = Own(new WorkshopService(Content, Requests, Storage, Planner, Station, Access, Equipment));
            Shop = Own(new ShopService(Content, Requests, Storage, Station, Access, Story));
            Day = Own(new DayCycleService(Requests, Access));
            _waysHome = new WaysHome(() => Map, Requests, RecallNumbers.Load(s_files));
            Expedition = Own(new ExpeditionService(
                Content, Requests, Day, Story, Access, Equipment, new TripLoot(Content, Storage, Equipment), _waysHome,
                new TripCrew(() => Session, () => Map, () => Flyers, () => Gear), Station));
            TripModules = new FakeTripModules(this);
            Expedition.AddParticipant(TripModules);

            EventBus<CheckpointReachedEvent>.Subscribe(_ => Checkpoints++);
            EventBus<NoticePostedEvent>.Subscribe(e => Notices.Add(e.Text));

            Storage.Restore(save?.Storage);
            Story.Restore(save?.Story);
            Station.Restore(save?.Station);
            Equipment.Restore(save?.Equipment);
            Shop.Restore(save?.Shop);
            Day.Restore(save?.Day);
            Expedition.Restore(save?.Expedition);
        }

        public ContentDatabase Content => s_content;
        public GameText Texts => s_texts;
        public RequestChannel Requests { get; }
        public CrewSession Session { get; } = new();
        public StorageService Storage { get; }
        public MaterialPlanner Planner { get; }
        public StoryService Story { get; }
        public StationAccess Access { get; }
        public StationService Station { get; }
        public EquipmentService Equipment { get; }
        public WorkshopService Workshop { get; }
        public ShopService Shop { get; }
        public DayCycleService Day { get; }
        public ExpeditionService Expedition { get; }
        public WaysHome WaysHome => _waysHome;
        public FakeTripMap Map { get; } = new();
        public FakeFlyers Flyers { get; } = new();
        public FakeGear Gear { get; } = new();
        public FakeTrade Trade { get; } = new();
        public FakeTripModules TripModules { get; }
        public int Checkpoints { get; private set; }
        public List<TextRef> Notices { get; } = new();

        public FakeCargo Cargo => (FakeCargo)Gear.Cargo;
        public FakeFlyer Me => (FakeFlyer)Flyers.Local;

        public string ObjectiveText => Texts.Get(Story.Objective);

        public ChapterSave Capture()
        {
            return new ChapterSave
            {
                Storage = Storage.Capture(),
                Story = Story.Capture(),
                Station = Station.Capture(),
                Equipment = Equipment.Capture(),
                Shop = Shop.Capture(),
                Day = Day.Capture(),
                Expedition = Expedition.Capture()
            }.ThroughText();
        }

        /// <summary>Quits and starts the game again from what is saved now.</summary>
        public ChapterRig Reload()
        {
            var save = Capture();
            Dispose();
            return new ChapterRig(save);
        }

        public void Give(params ItemAmount[] items)
        {
            foreach (var item in items)
            {
                Storage.Add(item.ItemId, item.Quantity);
            }
        }

        /// <summary>Exactly what a room's repair takes, as Cargo.</summary>
        public ItemAmount[] RepairCost(string roomId)
        {
            return new List<ItemAmount>(Content.Recipes.Get(Content.Rooms.Get(roomId).RepairRecipeId).Inputs).ToArray();
        }

        public void Depart()
        {
            foreach (var player in Session.Players)
            {
                if (!Expedition.OxygenOf(player).IsFull)
                {
                    Requests.Deliver(player, new PumpOxygenRequest { IsPumping = true });
                    Expedition.Step(Expedition.PumpFullSeconds);
                }
            }
            foreach (var player in Session.Players)
            {
                Requests.Deliver(player, new StartTripRequest());
            }
            Step(FakeTripMap.Outside);
        }

        public void EnterCinder()
        {
            Map.Current = new MapScene { Id = SceneIds.Cinder };
            EventBus<TripSceneChangedEvent>.Publish(new TripSceneChangedEvent(SceneIds.Belt, SceneIds.Cinder));
        }

        public void LeaveCinder()
        {
            Map.Current = Map.NewBelt();
            EventBus<TripSceneChangedEvent>.Publish(new TripSceneChangedEvent(SceneIds.Cinder, SceneIds.Belt));
        }

        public void Step(UnityEngine.Vector2 position)
        {
            if (Me != null)
            {
                Me.Position = position;
            }
            Step();
        }

        public void Step()
        {
            if (Expedition.IsRunning)
            {
                Expedition.Step(StepSeconds);
            }
        }

        public List<InteractionOption> Prompts(UnityEngine.Vector2 position)
        {
            Me.Position = position;
            var options = new List<InteractionOption>();
            _waysHome.Collect(Me, options);
            return options;
        }

        public void FlyHome()
        {
            var options = Prompts(FakeTripMap.InCorridor);
            _waysHome.Complete(Me, options[0]);
            Step();
        }

        public void FlyHomeFromBelt()
        {
            LeaveCinder();
            FlyHome();
        }

        public void RunOutOfOxygen()
        {
            EventBus<OxygenDepletedEvent>.Publish(new OxygenDepletedEvent(PlayerId.Local));
            Step();
        }

        /// <summary>A whole successful trip.</summary>
        public void Trip(params ItemAmount[] loot)
        {
            Depart();
            Cargo.ItemList.AddRange(loot);
            FlyHome();
        }

        /// <summary>A trip into Cinder that also tows a pod home.</summary>
        public void Rescue(string podId, params ItemAmount[] loot)
        {
            Depart();
            EnterCinder();
            LeaveCinder();
            EventBus<PodDeliveredEvent>.Publish(new PodDeliveredEvent(podId));
            Cargo.ItemList.AddRange(loot);
            FlyHome();
        }

        /// <summary>A trade session, closed the way the Trade module closes one.</summary>
        public void Sell(int tally, bool isOrderDelivered)
        {
            Storage.AddTally(tally);
            Day.CompletePhase();
            EventBus<TradeEndedEvent>.Publish(new TradeEndedEvent(tally, 0, isOrderDelivered));
        }

        public void Repair(string roomId) => Requests.Send(new RepairRoomRequest { RoomId = roomId });

        public void Sleep() => Requests.Send(new SleepRequest());

        public void Skip() => Requests.Send(new SkipPhaseRequest { Day = Day.Day, Phase = Day.Phase });

        public void Craft(string recipeId, int count = 1, bool canRefineMissing = false)
        {
            Requests.Send(new CraftRequest { RecipeId = recipeId, Count = count, CanRefineMissing = canRefineMissing });
        }

        public List<string> ReadScenes()
        {
            var read = new List<string>();
            while (Story.PendingSceneId != null)
            {
                read.Add(Story.PendingSceneId);
                Requests.Send(new FinishSceneRequest { SceneId = Story.PendingSceneId });
            }
            return read;
        }

        public void Cheat(DevCheat cheat, string id = null, int amount = 1)
        {
            EventBus<DevCheatEvent>.Publish(new DevCheatEvent(
                PlayerId.Local, new DevCheatRequest { Cheat = cheat, ItemId = id, Amount = amount }));
        }

        public void Dispose()
        {
            foreach (var service in _services)
            {
                service.Dispose();
            }
            _services.Clear();
            EventBusRegistry.ClearAll();
        }

        private T Own<T>(T service) where T : IDisposable
        {
            _services.Add(service);
            return service;
        }
    }
}
