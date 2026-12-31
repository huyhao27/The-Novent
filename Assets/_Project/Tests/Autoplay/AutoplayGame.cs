using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Content;
using Novent.Gameplay.Creatures;
using Novent.Gameplay.DayCycle;
using Novent.Gameplay.Equipment;
using Novent.Gameplay.Expedition;
using Novent.Gameplay.Gear;
using Novent.Gameplay.Hazards;
using Novent.Gameplay.Input;
using Novent.Gameplay.Interaction;
using Novent.Gameplay.Map;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Shop;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Workshop;
using Novent.Gameplay.Shop;
using Novent.Gameplay.Station;
using Novent.Gameplay.Storage;
using Novent.Gameplay.Story;
using Novent.Gameplay.Trade;
using Novent.Gameplay.Workshop;
using Novent.Tests.Gameplay.Content;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>
    /// The game without its screens: every real rules module on the shipped tables, one offline player,
    /// stepped by hand. Content, Simulation and Input are created here because their modules need frames
    /// or assets; the classes behind them are the real ones.
    /// </summary>
    internal sealed class AutoplayGame : IDisposable
    {
        // Fifteen minutes: more than a trip on every Oxygen Cache, or a whole port session.
        private const int PhaseStepLimit = 45000;

        private readonly ModuleInstaller _installer = new();
        private PlayerCommand _command;
        private int _phaseSteps;

        public AutoplayGame(int worldSeed)
        {
            EventBusRegistry.ClearAll();
            Services.Reset();
            var simulation = new Novent.Gameplay.Simulation.Simulation();
            var commands = new PlayerCommands();
            commands.SetOverride(() => _command);
            simulation.Add(commands);
            Services.Register<ISimulation>(simulation);
            Services.Register<IPlayerCommands>(commands);
            Services.Register<INetSession>(new OfflineSession(worldSeed));
            Services.Register<IRequestChannel>(new RequestChannel(() => PlayerId.Local));
            Services.Register(new SaveService(new MemorySaveStore()));
            Services.Register<IContentDatabase>(new ContentDatabase(ProjectContent.Read("Tables", "*.csv")));
            Services.Register<IContentFiles>(new ContentFiles(ProjectContent.Read("Maps", "*.json")));
            _installer.Install(new IGameModule[]
            {
                new InteractionModule(), new StorageModule(), new StoryModule(), new StationModule(),
                new EquipmentModule(), new WorkshopModule(), new ShopModule(), new DayCycleModule(),
                new ExpeditionModule(), new MapModule(), new HazardsModule(), new CreaturesModule(),
                new GearModule(), new PlayerModule(), new TradeModule()
            });
        }

        public ISimulation Simulation => Services.Get<ISimulation>();
        public IContentDatabase Content => Services.Get<IContentDatabase>();
        public IInteractions Interactions => Services.Get<IInteractions>();
        public IStorage Storage => Services.Get<IStorage>();
        public IMaterialPlanner Planner => Services.Get<IMaterialPlanner>();
        public IStory Story => Services.Get<IStory>();
        public IStation Station => Services.Get<IStation>();
        public IEquipment Equipment => Services.Get<IEquipment>();
        public IWorkshop Workshop => Services.Get<IWorkshop>();
        public IShop Shop => Services.Get<IShop>();
        public IDayCycle Day => Services.Get<IDayCycle>();
        public IExpedition Expedition => Services.Get<IExpedition>();
        public IStationOxygen Oxygen => Services.Get<IStationOxygen>();
        public ITripMap Map => Services.Get<ITripMap>();
        public ICreatures Creatures => Services.Get<ICreatures>();
        public IGear Gear => Services.Get<IGear>();
        public IFlyer Flyer => Services.Get<IFlyers>().Local;
        public IRescuePods Pods => Services.Get<IRescuePods>();
        public IWalker Walker => Services.Get<IWalker>();
        public ITrade Trade => Services.Get<ITrade>();

        /// <summary>Simulated seconds since the game started.</summary>
        public float Seconds => Simulation.Tick * Simulation.StepSeconds;

        public void Send<TRequest>(TRequest request) where TRequest : struct
        {
            Services.Get<IRequestChannel>().Send(request);
        }

        /// <summary>A new part of the day begins; the limit against getting stuck counts again from zero.</summary>
        public void BeginPhase()
        {
            _phaseSteps = 0;
        }

        /// <summary>One step with these keys. Presses follow from what was held the step before, as on a keyboard.</summary>
        public void Step(PlayerCommand command)
        {
            _phaseSteps++;
            if (_phaseSteps > PhaseStepLimit)
            {
                Assert.Fail($"Stuck in {Day.Phase} of day {Day.Day} for {_phaseSteps * Simulation.StepSeconds:0}s: "
                    + $"scene {Map.Current?.Id ?? "station"} at {(Flyer != null ? Flyer.Position : Walker.Position)}, "
                    + $"goal {Story.Objective}.");
            }
            command.InteractPressed = command.InteractHeld && !_command.InteractHeld;
            command.FirePressed = command.FireHeld && !_command.FireHeld;
            _command = command;
            Simulation.StepOnce();
        }

        /// <summary>
        /// False when the key was down the last step without holding anything: it has to come up once
        /// before it counts again.
        /// </summary>
        public bool CanHold(InteractionButton button)
        {
            var wasHeld = button == InteractionButton.Recall ? _command.RecallHeld
                : button == InteractionButton.Bottle ? _command.BottleHeld
                : _command.InteractHeld;
            return !wasHeld || Interactions.Hold.HasValue;
        }

        public void Dispose()
        {
            _installer.UninstallAll();
            Services.Reset();
            EventBusRegistry.ClearAll();
        }
    }
}
