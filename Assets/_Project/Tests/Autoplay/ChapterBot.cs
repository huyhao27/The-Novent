using System;
using System.Collections.Generic;
using System.Text;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Shop;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Workshop;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Autoplay
{
    /// <summary>
    /// Plays chapter 1 in story order, day by day, through what a player can press or ask for. It knows the
    /// rules a player is told, never what a trip hides.
    /// </summary>
    internal sealed class ChapterBot : IDisposable
    {
        private const string ValveEntry = "SHP-01";
        private const string SalvageCutter = "TOL-606";
        private const int DaysWithoutProgress = 4;
        private const int DayLimit = 25;
        private const float CarelessSeconds = 600f;
        private const int MenuFamilies = 4;

        private static readonly string[] s_rooms =
        {
            GameIds.RoomMooring, GameIds.RoomWorkshop, GameIds.RoomComms, GameIds.RoomPort, GameIds.RoomEngine
        };

        private readonly AutoplayGame _game;
        private readonly StationLife _life;
        private readonly Goals _goals;
        private readonly Shopping _shopping;
        private readonly StringBuilder _report = new();
        private TripLog _log;
        private string _progress;
        private int _progressDay = 1;

        public ChapterBot(AutoplayGame game)
        {
            _game = game;
            _life = new StationLife(game);
            _goals = new Goals(game);
            _shopping = new Shopping(game.Content);
            EventBus<PlayerHitEvent>.Subscribe(HandleHit);
            EventBus<CacheUsedEvent>.Subscribe(HandleCache);
            EventBus<MilestoneReachedEvent>.Subscribe(HandleMilestone);
        }

        public string Report => _report.ToString();

        /// <summary>Stays out until the Oxy is gone, to see what that costs.</summary>
        public bool IsCareless { get; set; }

        public int Trips { get; private set; }

        /// <summary>Lowest Oxy on any trip.</summary>
        public float LowestOxygen { get; private set; } = float.MaxValue;

        public bool IsChapterOver => _game.Story.HasFlag(StoryFlags.ChapterEndSeen);

        public void Dispose()
        {
            EventBus<PlayerHitEvent>.Unsubscribe(HandleHit);
            EventBus<CacheUsedEvent>.Unsubscribe(HandleCache);
            EventBus<MilestoneReachedEvent>.Unsubscribe(HandleMilestone);
            _life.Dispose();
        }

        /// <summary>Plays until the condition holds. Fails when days go by and the story does not move.</summary>
        public void PlayUntil(Func<bool> isEnough)
        {
            _life.Enter();
            while (true)
            {
                Assert.That(_game.Day.Day, Is.LessThanOrEqualTo(DayLimit), "The chapter takes far too many days.");
                _game.BeginPhase();
                Manage();
                if (isEnough())
                {
                    return;
                }
                PlayPhase();
                CheckStall();
            }
        }

        private void PlayPhase()
        {
            switch (_game.Day.Phase)
            {
                case DayPhase.Morning:
                case DayPhase.Afternoon:
                    Travel();
                    break;
                case DayPhase.Evening when _game.Trade.CheckOpen().IsOk:
                    Trade();
                    break;
                default:
                    Sleep();
                    break;
            }
        }

        private void Sleep()
        {
            _life.Visit(StationRooms.CryoPods);
            var day = _game.Day.Day;
            Assert.That(_game.Day.CheckSleep().IsOk, $"Cannot sleep: {_game.Day.CheckSleep().Reason}");
            _game.Send(new SleepRequest());
            _game.Step(default);
            Assert.That(_game.Day.Day, Is.EqualTo(day + 1), "Sleeping did not start a new day.");
        }

        // ---- Station ----

        private void Manage()
        {
            WatchScenes();
            for (var i = 0; i < 12 && BuildSomething(); i++)
            {
                WatchScenes();
            }
            if (_game.Station.IsWorking(GameIds.RoomEngine) && !IsChapterOver)
            {
                WatchScenes();
                _game.Send(new FinishChapterRequest());
                _game.Step(default);
                Assert.That(IsChapterOver, "The engine runs but the chapter does not end.");
            }
        }

        private void WatchScenes()
        {
            for (var i = 0; _game.Story.PendingSceneId != null; i++)
            {
                Assert.That(i, Is.LessThan(20), $"Scene {_game.Story.PendingSceneId} does not end.");
                _game.Send(new FinishSceneRequest { SceneId = _game.Story.PendingSceneId });
                _game.Step(default);
            }
        }

        private bool BuildSomething()
        {
            foreach (var room in s_rooms)
            {
                if (room != GameIds.RoomEngine && !_game.Station.IsWorking(room) && _game.Station.CheckRepair(room).IsOk)
                {
                    return Repair(room);
                }
            }
            return CraftNext() || PrepareEngine();
        }

        private bool Repair(string room)
        {
            _life.Visit(room);
            _game.Send(new RepairRoomRequest { RoomId = room });
            _game.Step(default);
            Assert.That(_game.Station.IsWorking(room), $"{room} was not repaired.");
            Tell("repaired " + room);
            return true;
        }

        private bool CraftNext()
        {
            foreach (var goalId in _goals.Ahead())
            {
                if (_game.Content.Upgrades.TryGet(goalId, out var upgrade))
                {
                    if (TryBuyTool(upgrade))
                    {
                        return true;
                    }
                    continue;
                }
                var recipe = _game.Content.Recipes.Get(goalId);
                if (!recipe.IsWorkshopRecipe)
                {
                    // Never spend what the next room needs on a tool.
                    if (goalId != "RPR-ENG1")
                    {
                        return false;
                    }
                    continue;
                }
                if (_game.Workshop.CheckCraft(goalId, 1, true).IsOk)
                {
                    Craft(goalId, 1, true);
                    Tell("crafted " + recipe.OutputId);
                    return true;
                }
            }
            return false;
        }

        private bool TryBuyTool(UpgradeDef upgrade)
        {
            var canRefine = !_game.Equipment.CheckUpgrade(upgrade.Id).IsOk;
            if (canRefine && !_game.Equipment.CheckUpgrade(upgrade.Id, true).IsOk)
            {
                return false;
            }
            _life.Visit(GameIds.RoomWorkshop);
            _game.Send(new UpgradeRequest { UpgradeId = upgrade.Id, CanRefineMissing = canRefine });
            _game.Step(default);
            Assert.That(_game.Equipment.LevelOf(upgrade.TargetId), Is.EqualTo(upgrade.ToLevel), $"{upgrade.Id} was not bought.");
            Tell("bought " + upgrade.TargetId);
            return true;
        }

        private void Craft(string recipeId, int count, bool canRefine)
        {
            _life.Visit(GameIds.RoomWorkshop);
            var output = _game.Content.Recipes.Get(recipeId).OutputId;
            var before = _game.Storage.Count(output);
            _game.Send(new CraftRequest { RecipeId = recipeId, Count = count, CanRefineMissing = canRefine });
            _game.Step(default);
            Assert.That(_game.Storage.Count(output) > before || _game.Equipment.Owns(output), $"{recipeId} was not crafted.");
        }

        private bool PrepareEngine()
        {
            // The first order comes on day 1 now, so the late game is told by the rooms.
            if (!_game.Station.IsWorking(GameIds.RoomComms) || !_game.Station.IsWorking(GameIds.RoomPort)
                || _game.Station.IsWorking(GameIds.RoomEngine))
            {
                return false;
            }
            if (_game.Shop.CheckBuy(ValveEntry).IsOk)
            {
                Buy(ValveEntry);
                Tell("bought the valve");
                return true;
            }
            foreach (var input in _game.Content.Recipes.Get(_game.Content.Rooms.Get(GameIds.RoomEngine).RepairRecipeId).Inputs)
            {
                var lack = input.Quantity - _game.Storage.Count(input.ItemId);
                var recipe = Refining(input.ItemId);
                if (lack > 0 && recipe != null && _game.Workshop.MaxCraftable(recipe, false) > 0)
                {
                    Craft(recipe, Math.Min(lack, _game.Workshop.MaxCraftable(recipe, false)), false);
                    return true;
                }
            }
            return _game.Station.CheckRepair(GameIds.RoomEngine).IsOk ? Repair(GameIds.RoomEngine) : BuyMissing();
        }

        // Only money the valve no longer needs.
        private bool BuyMissing()
        {
            if (_game.Storage.Count(GameIds.Valve) == 0)
            {
                return false;
            }
            var missing = _goals.Missing();
            foreach (var entry in _game.Shop.Offers)
            {
                if (missing.ContainsKey(entry.ItemId) && _game.Shop.CheckBuy(entry.Id).IsOk)
                {
                    Buy(entry.Id);
                    return true;
                }
            }
            return false;
        }

        private void Buy(string entryId)
        {
            _life.Visit(GameIds.RoomComms);
            var tally = _game.Storage.Tally;
            _game.Send(new BuyRequest { EntryId = entryId });
            _game.Step(default);
            Assert.That(_game.Storage.Tally, Is.LessThan(tally), $"{entryId} was not bought.");
        }

        private string Refining(string itemId)
        {
            foreach (var recipe in _game.Content.Recipes.All)
            {
                if (recipe.Use == "Refine" && recipe.OutputId == itemId)
                {
                    return recipe.Id;
                }
            }
            return null;
        }

        // ---- Trips ----

        private void Travel()
        {
            var plan = PlanTrip();
            Pack(plan);
            _shopping.SetMissing(_goals.Missing());
            _life.Visit(StationRooms.Airlock);
            Assert.That(_game.Expedition.CheckDepart().IsOk, $"Cannot depart: {_game.Expedition.CheckDepart().Reason}");
            if (!_game.Oxygen.OxygenOf(PlayerId.Local).IsFull)
            {
                _game.Send(new PumpOxygenRequest { IsPumping = true, DepartWhenFull = true });
                var steps = (int)Math.Ceiling(_game.Oxygen.PumpFullSeconds / _game.Simulation.StepSeconds);
                for (var i = 0; i < steps && _game.Expedition.Current == null; i++)
                {
                    _game.Step(default);
                }
            }
            else
            {
                _game.Send(new StartTripRequest());
            }
            _game.Step(default);
            Assert.That(_game.Expedition.Current, Is.Not.Null, "The trip did not start.");

            _log = new TripLog();
            var day = _game.Day.Day;
            var phase = _game.Day.Phase;
            var grams = 0;
            var pilot = new Pilot(_game, _log);
            var gatherer = new Gatherer(_game, pilot, _log);
            var belt = new BeltRun(_game, pilot, gatherer, new Hunter(_game, pilot, _log), _shopping, _log);
            belt.Arrive();
            pilot.Stepped += () => grams = _game.Gear.Cargo.UsedGrams;
            Fly(plan, pilot, gatherer, belt);
            if (pilot.IsOut)
            {
                Assert.Fail($"The trip does not end; at {pilot.Position} with Oxy {_game.Flyer.Oxygen}.");
            }

            Trips++;
            _log.Result = _game.Expedition.LastResult;
            _log.CargoGrams = grams;
            LowestOxygen = Math.Min(LowestOxygen, _log.LowestOxygen);
            _report.AppendLine($"Day {day} {phase} trip [{plan}]: {_log.Describe()}");
            _log = null;
            _game.Step(default);
            _life.Enter();
            Choose();
        }

        private void Fly(TripPlan plan, Pilot pilot, Gatherer gatherer, BeltRun belt)
        {
            if ((plan & TripPlan.Cinder) != 0)
            {
                if (belt.EnterCinder())
                {
                    new CinderRun(_game, pilot, gatherer, _log).Play(plan);
                }
                else
                {
                    _log.Note("did not reach Cinder");
                }
            }
            if (pilot.IsOut)
            {
                belt.Gather(plan.HasFlag(TripPlan.Hunt));
                if (IsCareless)
                {
                    pilot.Wait(CarelessSeconds);
                }
                belt.GoHome();
            }
        }

        private TripPlan PlanTrip()
        {
            var story = _game.Story;
            if (_game.Station.IsWorking(GameIds.RoomMooring) && !story.HasReached(GameIds.MilestoneIngrid))
            {
                return TripPlan.RescueIngrid | TripPlan.LootCinder;
            }
            if (_game.Equipment.Owns(GameIds.PowerKey) && !story.HasReached(GameIds.MilestoneLinh))
            {
                return TripPlan.RescueLinh | TripPlan.LootCinder;
            }
            if (!story.HasReached(GameIds.MilestoneFirstOrder))
            {
                return TripPlan.Gather;
            }
            if (!story.HasFlag(StoryFlags.BossLootHome))
            {
                var isArmed = _game.Equipment.Owns(GameIds.PlasmaRifle);
                if (isArmed || story.HasFlag(StoryFlags.BossDefeated))
                {
                    return TripPlan.FightBoss;
                }
            }
            return TripPlan.Hunt;
        }

        private void Pack(TripPlan plan)
        {
            var wanted = new List<string> { GameIds.PlasmaTether, GameIds.MiningDrill };
            if (plan.HasFlag(TripPlan.FightBoss))
            {
                wanted.Add(GameIds.PlasmaRifle);
            }
            wanted.Add(SalvageCutter);
            wanted.RemoveAll(tool => !_game.Equipment.Owns(tool));
            var isAtLocker = false;
            for (var slot = 0; slot < wanted.Count; slot++)
            {
                if (Contains(_game.Equipment.LoadoutOf(PlayerId.Local), wanted[slot]))
                {
                    continue;
                }
                if (!isAtLocker)
                {
                    _life.Visit(StationRooms.Airlock);
                    isAtLocker = true;
                }
                _game.Send(new SetLoadoutRequest { Slot = slot, ToolId = wanted[slot] });
                _game.Step(default);
                Assert.That(_game.Equipment.LoadoutOf(PlayerId.Local)[slot], Is.EqualTo(wanted[slot]));
            }
        }

        // Out of Oxy: one thing may be kept.
        private void Choose()
        {
            var result = _game.Expedition.LastResult;
            if (!result.IsAwaitingChoice)
            {
                return;
            }
            var request = new KeepItemRequest();
            if (result.Items.Count > 0)
            {
                request.ItemId = result.Items[0].ItemId;
            }
            else
            {
                request.SpecimenId = result.Specimens[0].Id;
            }
            _game.Send(request);
            _game.Step(default);
            Assert.That(result.IsAwaitingChoice, Is.False, "The keep choice stays open.");
        }

        // ---- Trade ----

        private void Trade()
        {
            var menu = PlanMenu();
            if (menu.Count == 0)
            {
                Sleep();
                return;
            }
            _life.Visit(GameIds.RoomPort);
            var plan = _game.Trade.PlanMenu(menu);
            Assert.That(plan.Verdict.IsOk, $"The menu is refused: {plan.Verdict.Reason}");
            var tally = _game.Storage.Tally;
            _game.Send(new OpenTradeRequest { Menu = menu.ToArray() });
            _game.Step(default);
            Assert.That(_game.Trade.Session, Is.Not.Null, "The port did not open.");
            Assert.That(new PortWorker(_game).Work(), "The port never closes.");
            var report = _game.Trade.LastReport;
            var text = new StringBuilder($"Day {_game.Day.Day} port [{report.Stage}]: ");
            foreach (var line in menu)
            {
                text.Append($"{line.ProductKey}x{line.Quantity} ");
            }
            text.Append($"-> {report.OrdersDelivered}/{report.OrdersTaken} orders, services {report.ServicesDone}, +{report.Tally} Tally ({tally} -> {_game.Storage.Tally}), rep {report.ReputationAfter}");
            _report.AppendLine(text.ToString());
            _life.Enter();
        }

        private List<MenuLine> PlanMenu()
        {
            var menu = new List<MenuLine>();
            var offers = new List<ProductOffer>(_game.Trade.Offers());
            if (_game.Trade.NextStage == TradeStage.Tutorial)
            {
                menu.Add(new MenuLine { ProductKey = "CGO-101", Quantity = 1 });
                return menu;
            }
            // The broken port sells only what the next task can spare; with nothing spare the crew sleeps.
            if (_game.Trade.NextStage == TradeStage.Temporary)
            {
                if (_game.Trade.SuggestedPortions > 0)
                {
                    menu.Add(new MenuLine { ProductKey = "CGO-101", Quantity = _game.Trade.SuggestedPortions });
                }
                return menu;
            }
            offers.Sort((a, b) => b.Price.CompareTo(a.Price));
            var spent = new Dictionary<string, int>();
            foreach (var offer in offers)
            {
                var count = Math.Min(offer.Max, Affordable(offer, spent));
                if (menu.Count < MenuFamilies && count > 0)
                {
                    menu.Add(new MenuLine { ProductKey = offer.ProductKey, Quantity = count });
                    foreach (var input in Inputs(offer))
                    {
                        spent.TryGetValue(input.ItemId, out var used);
                        spent[input.ItemId] = used + input.Quantity * count;
                    }
                }
            }
            return menu;
        }

        private IReadOnlyList<ItemAmount> Inputs(ProductOffer offer)
        {
            var product = _game.Content.TradeProducts.Get(offer.ProductId);
            return _game.Content.Recipes.Get(product.RecipeId).Inputs;
        }

        // Specimens are counted by the offer itself; materials are shared between lines and with the next goals.
        private int Affordable(ProductOffer offer, Dictionary<string, int> spent)
        {
            var count = int.MaxValue;
            foreach (var input in Inputs(offer))
            {
                if (!input.ItemId.StartsWith(GameIds.SpeciesPrefix, StringComparison.Ordinal))
                {
                    spent.TryGetValue(input.ItemId, out var used);
                    count = Math.Min(count, Math.Max(0, _goals.Surplus(input.ItemId) - used) / input.Quantity);
                }
            }
            return count;
        }

        // ---- Bookkeeping ----

        private void CheckStall()
        {
            var story = _game.Story;
            var progress = $"{story.CurrentMilestoneId}|{_goals.Ahead().Count}|{_game.Storage.Tally}|{story.HasFlag(StoryFlags.BossLootHome)}";
            if (progress != _progress)
            {
                _progress = progress;
                _progressDay = _game.Day.Day;
            }
            if (_game.Day.Day - _progressDay >= DaysWithoutProgress)
            {
                var missing = new StringBuilder();
                foreach (var pair in _goals.Missing())
                {
                    missing.Append($"{pair.Key}x{pair.Value} ");
                }
                Assert.Fail($"No progress since day {_progressDay}: milestone {story.CurrentMilestoneId}, "
                    + $"goal {story.Objective}, still missing {missing}");
            }
        }

        private void Tell(string text)
        {
            _report.AppendLine($"Day {_game.Day.Day} {_game.Day.Phase}: {text}");
        }

        private void HandleHit(PlayerHitEvent e)
        {
            if (_log != null)
            {
                _log.Hits++;
                _log.OxygenLostToHits += e.Hit.OxygenDamage;
            }
        }

        private void HandleCache(CacheUsedEvent e)
        {
            if (_log != null)
            {
                _log.Caches++;
            }
        }

        private void HandleMilestone(MilestoneReachedEvent e)
        {
            Tell("milestone " + e.MilestoneId);
        }

        private static bool Contains(IReadOnlyList<string> list, string value)
        {
            foreach (var entry in list)
            {
                if (entry == value)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
