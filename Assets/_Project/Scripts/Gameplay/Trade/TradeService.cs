using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>Opens and settles trading hours, steps the open one and handles the Trade requests.</summary>
    public sealed partial class TradeService : ITrade, ITradePreparation, ISyncedTrade, IVipTrade, ISyncedVipTrade, ISimulationSystem, IDisposable
    {
        private readonly IRequestChannel _requests;
        private readonly IStorageAuthority _storage;
        private readonly IStoryAuthority _story;
        private readonly IDayCycleAuthority _day;
        private readonly IStation _station;
        private readonly SaveService _save;
        private readonly Func<INetSession> _net;
        private readonly Func<int, ITradeRandom> _random;
        private readonly Func<int, ITradeRandom> _serviceRandom;
        private readonly Func<int, ITradeRandom> _professionRandom;
        private readonly TradeSettings _settings;
        private readonly TradeBalance _balance;
        private readonly ProductCatalog _catalog;
        private readonly MenuPlanner _planner;
        private readonly PortLayout _layout;
        private readonly List<PlayerId> _carriers = new();
        private readonly Dictionary<PlayerId, double> _heldUntil = new();
        private readonly Func<double> _clock;
        private readonly IContentDatabase _content;
        private readonly VipCustomers _vip;

        private TradeSaveData _data = new();
        private TradeSession _session;
        private INetSession _sessionCrew;
        private bool _isAbandonPending;
        private VipTradeSnapshot? _syncedVip;

        /// <param name="random">The random stream of a given day's session.</param>
        /// <param name="serviceRandom">A second stream of that day, for what the services hold.</param>
        /// <param name="professionRandom">A separate stream of that day, for ship appearances.</param>
        public TradeService(IRequestChannel requests, IContentDatabase content, IStorageAuthority storage,
            IStoryAuthority story, IDayCycleAuthority day, IStation station, SaveService save,
            Func<INetSession> net, Func<int, ITradeRandom> random, Func<int, ITradeRandom> serviceRandom,
            Func<int, ITradeRandom> professionRandom, TradeSettings settings, Func<double> clock = null)
        {
            _requests = requests;
            _content = content;
            _storage = storage;
            _story = story;
            _day = day;
            _station = station;
            _save = save;
            _net = net;
            _clock = clock ?? (() => UnityEngine.Time.realtimeSinceStartupAsDouble);
            _random = random;
            _serviceRandom = serviceRandom;
            _professionRandom = professionRandom;
            _settings = settings ?? new TradeSettings();
            _balance = new TradeBalance(content);
            _vip = new VipCustomers(content, storage, _balance, _data);
            _catalog = new ProductCatalog(content, _balance.WastePerProduct);
            _planner = new MenuPlanner(_catalog, _balance, storage);
            _layout = new PortLayout(_settings, _balance.InteractRange);

            _requests.Register<OpenTradeRequest>(HandleOpen);
            _requests.Register<EditTradeMenuRequest>(HandleEditMenu);
            _requests.Register<ReadyTradeRequest>(HandleReady);
            _requests.Register<VoteSkipEveningRequest>(HandleSkipVote);
            _requests.Register<BuyTraderOxygenRequest>(HandleBuyOxygen);
            _requests.Register<TakeProductRequest>(HandleTake);
            _requests.Register<PutProductRequest>(HandlePut);
            _requests.Register<StashProductRequest>(HandleStash);
            _requests.Register<DeliverProductRequest>(HandleDeliver);
            _requests.Register<AcceptServiceRequest>(HandleAccept);
            _requests.Register<DeclineServiceRequest>(HandleDecline);
            _requests.Register<SealLeakRequest>(HandleSeal);
            _requests.Register<PickModuleRequest>(HandlePick);
            _requests.Register<DisposeWasteRequest>(HandleDispose);
            _requests.Register<ResetDockRequest>(HandleReset);
            _requests.Register<SetTradeWorkRequest>(HandleWork);
            EventBus<WorldSavingEvent>.Subscribe(HandleWorldSaving);
            EventBus<WorldOpenedEvent>.Subscribe(HandleWorldOpened);
        }

        /// <summary>This machine's walker and prompts; null without one (tests, dedicated rules).</summary>
        public ITradePresence Presence { get; set; }

        /// <summary>Saves the world once materials are committed, so quitting cannot undo it.</summary>
        public Action SaveWorld { get; set; }

        /// <summary>True when the crew is out or back in the menu; a session cannot go on then.</summary>
        public Func<bool> IsAway { get; set; }

        /// <summary>The station's own rule for acting at all, such as a failed trip still waiting for a choice.</summary>
        public Func<Verdict> CheckInside { get; set; }

        /// <summary>The crew's tools; null without them, and then no power key counts as made.</summary>
        public Func<IEquipment> Equipment { get; set; }

        public int Order => SimulationOrder.Trade;

        public bool IsRunning => Session != null || _isAbandonPending;

        bool ISimulationSystem.IsRunning => IsRunning || _hasEnteredReplica
            || (_net().IsHost && (IsSkipPending || _draft != null
                || _day.Phase == DayPhase.Evening && IsCoop));

        public ITradeSession Session => _net().IsHost ? _session : _replica;

        public PortLayout Port => _layout;

        public IPortLayout Layout => _layout;

        public TradeReport LastReport { get; private set; }

        public TextRef Notice { get; private set; }

        public int Reputation => _net().IsHost ? _data.reputation : _viewReputation;

        public int Rank => _balance.RankFor(Reputation);

        public int HighestRank => _net().IsHost ? _data.highestRank : _viewHighestRank;

        public int SessionsPlayed => _net().IsHost ? _data.sessionsPlayed : _viewSessionsPlayed;

        public string PendingSceneId => _syncedVip.HasValue ? _syncedVip.Value.PendingSceneId : _vip.PendingSceneId;
        public string VisitingGuestId => _syncedVip.HasValue ? _syncedVip.Value.VisitingGuestId : _vip.VisitingGuestId;
        public string VisitLineId => _syncedVip.HasValue ? _syncedVip.Value.VisitLineId : _vip.VisitLineId;
        public int ElonkoFlightLaps => _syncedVip?.ElonkoFlightLaps ?? _vip.ElonkoFlightLaps;
        public bool HasTrumboSign => _syncedVip?.HasTrumboSign ?? _vip.HasTrumboSign;

        public VipTradeSnapshot CaptureVipState()
        {
            return new VipTradeSnapshot
            {
                PendingSceneId = _vip.PendingSceneId,
                VisitingGuestId = _vip.VisitingGuestId,
                VisitLineId = _vip.VisitLineId,
                IsCoreRecipeUnlocked = _vip.IsRecipeUnlocked(VipOrder.Core),
                IsSignRecipeUnlocked = _vip.IsRecipeUnlocked(VipOrder.Sign),
                HasTrumboSign = _vip.HasTrumboSign,
                ElonkoFlightLaps = _vip.ElonkoFlightLaps
            };
        }

        public void ApplyVipState(VipTradeSnapshot? snapshot)
        {
            _syncedVip = snapshot;
            EventBus<StoryChangedEvent>.Publish(new StoryChangedEvent());
        }

        public bool IsRecipeUnlocked(string recipeId)
        {
            return !_syncedVip.HasValue ? _vip.IsRecipeUnlocked(recipeId) : recipeId switch
            {
                VipOrder.Core => _syncedVip.Value.IsCoreRecipeUnlocked,
                VipOrder.Sign => _syncedVip.Value.IsSignRecipeUnlocked,
                _ => false
            };
        }
        public MaterialPlan PlanCraft(string recipeId) => _vip.PlanCraft(recipeId);

        public bool TryCraft(string recipeId)
        {
            return _net().IsHost && !IsRunning && _station.IsWorking(GameIds.RoomWorkshop)
                && (CheckInside?.Invoke() ?? Verdict.Ok).IsOk && _vip.TryCraft(recipeId);
        }

        public bool TryQueueBeforeSleep()
        {
            if (!_net().IsHost || IsRunning || _day.Phase is not (DayPhase.Evening or DayPhase.Sleep)
                || !(CheckInside?.Invoke() ?? Verdict.Ok).IsOk
                || !_vip.QueueScene(_day.Day, false, _story.HasReached(GameIds.MilestoneLinh), _story.HasBlockingVipScenes))
            {
                return false;
            }
            _story.QueueVipScene(_vip.PendingSceneId);
            SaveWorld?.Invoke();
            EventBus<StoryChangedEvent>.Publish(new StoryChangedEvent());
            return true;
        }

        public bool TryFinishScene(string sceneId, bool isCrewRead = false)
        {
            if (!_net().IsHost || IsRunning
                || (!isCrewRead && (_story.HasMainScenes || !(CheckInside?.Invoke() ?? Verdict.Ok).IsOk))
                || !_vip.TryFinishScene(sceneId, _day.Day, out var reputation))
            {
                return false;
            }
            if (reputation != 0)
            {
                ChangeReputation(reputation);
            }
            return true;
        }

        public void MainSceneFinished(bool keepPending = false)
        {
            if (_net().IsHost && _day.Phase is DayPhase.Evening or DayPhase.Sleep)
            {
                _vip.MarkMainSceneSeen(_day.Day, keepPending);
            }
        }

        public TradeStage NextStage
        {
            get
            {
                if (!_story.HasReached(GameIds.MilestoneFirstOrder))
                {
                    return TradeStage.Tutorial;
                }
                // Derived from the repaired rooms, no flag of its own (G79).
                if (!_station.IsWorking(GameIds.RoomComms) || !_station.IsWorking(GameIds.RoomPort))
                {
                    return TradeStage.Temporary;
                }
                return _story.HasFlag(StoryFlags.WasteDisposed) && _story.HasFlag(StoryFlags.FabricatorCooled)
                    ? TradeStage.Stage2
                    : TradeStage.Stage1;
            }
        }

        public TradeBalance Balance => _balance;

        public TextRef ProductName(string productKey)
        {
            return _catalog.Get(productKey).Name;
        }

        public Verdict CheckOpen()
        {
            if (Session != null)
            {
                return Verdict.No("trade.open.running");
            }
            if (IsAway != null && IsAway())
            {
                return Verdict.No("trade.open.away");
            }
            Verdict inside = CheckInside?.Invoke() ?? Verdict.Ok;
            if (!inside.IsOk)
            {
                return inside;
            }
            // An unrepaired port still has one berth (G1).
            if (!_station.IsWorking(GameIds.RoomMooring))
            {
                return Verdict.No("trade.open.rooms");
            }
            if (_isAbandonPending || _day.Phase == DayPhase.Sleep)
            {
                return Verdict.No("trade.open.sleep");
            }
            return _day.Phase == DayPhase.Evening ? Verdict.Ok : Verdict.No("trade.open.notEvening");
        }

        public IReadOnlyList<ProductOffer> Offers(IReadOnlyList<MenuLine> menu = null)
        {
            return _planner.Offers(menu);
        }

        public MenuPlan PlanMenu(IReadOnlyList<MenuLine> lines)
        {
            return _planner.Plan(lines, NextStage);
        }

        public float NextDuration => (float)(NextStage is TradeStage.Tutorial or TradeStage.Temporary
            ? _balance.TemporaryDuration
            : _balance.SessionDuration);

        public int SuggestedPortions => _planner.SpareTemporaryPortions(NextRequiredMaterials());

        // Sold on the report screen of a broken port's session, until the shop takes over (G86).
        public Verdict CheckTraderOxygen(out int price)
        {
            var entry = OxygenEntry();
            price = entry?.Price ?? 0;
            if (entry == null || LastReport is not { IsTemporary: true } || _station.IsWorking(GameIds.RoomComms))
            {
                return Verdict.No("trade.oxygen.none");
            }
            if (LastReport.OxygenSold >= _balance.TraderOxygenStock)
            {
                return Verdict.No("trade.oxygen.sold");
            }
            Verdict inside = CheckInside?.Invoke() ?? Verdict.Ok;
            if (!inside.IsOk)
            {
                return inside;
            }
            return _storage.Tally < price ? Verdict.No("storage.need-tally", price) : Verdict.Ok;
        }

        private void HandleBuyOxygen(PlayerId sender, BuyTraderOxygenRequest request)
        {
            if (!IsMember(sender) || ((_isCoopSession || IsCoop) && (LastReport == null || request.Day != LastReport.Day
                    || request.OxygenSold != LastReport.OxygenSold || !(IsAtStation?.Invoke(sender) ?? true)))
                || !CheckTraderOxygen(out var price).IsOk || !_storage.TrySpendTally(price))
            {
                return;
            }
            LastReport.OxygenSold++;
            var entry = OxygenEntry();
            _storage.Add(entry.ItemId, entry.Quantity);
            EventBus<ItemBoughtEvent>.Publish(new ItemBoughtEvent(entry.Id));
            EventBus<CheckpointReachedEvent>.Publish(new CheckpointReachedEvent());
        }

        private ShopEntryDef OxygenEntry()
        {
            foreach (var entry in _content.ShopEntries.All)
            {
                if (entry.ItemId == GameIds.OxygenBottle)
                {
                    return entry;
                }
            }
            return null;
        }

        // The next thing the chapter cannot go on without: a room to repair, or the power key (G85).
        private IReadOnlyList<ItemAmount> NextRequiredMaterials()
        {
            if (_station.IsWorking(GameIds.RoomWorkshop) && !_story.HasReached(GameIds.MilestoneLinh)
                && Equipment?.Invoke()?.Owns(GameIds.PowerKey) != true)
            {
                foreach (var recipe in _content.Recipes.All)
                {
                    if (recipe.OutputId == GameIds.PowerKey)
                    {
                        return recipe.Inputs;
                    }
                }
            }
            foreach (var roomId in new[] { GameIds.RoomWorkshop, GameIds.RoomComms, GameIds.RoomPort })
            {
                if (!_station.IsWorking(roomId))
                {
                    return _content.Recipes.Get(_content.Rooms.Get(roomId).RepairRecipeId).Inputs;
                }
            }
            return null;
        }

        public void Step(float deltaTime)
        {
            if (!_net().IsHost)
            {
                StepReplica(deltaTime);
                return;
            }
            StepPreparation();
            if (_isAbandonPending)
            {
                Abandon();
                return;
            }
            if (_session == null)
            {
                return;
            }
            // Leaving mid-session is settled when the world is opened again, from the saved flag.
            if (IsAway != null && IsAway())
            {
                Discard();
                return;
            }
            ReleaseGonePlayers();
            Presence?.Step();
            var hasServicePrompt = Presence?.HasServicePrompt == true;
            _session.Step(deltaTime);
            if (_session.IsOver)
            {
                Settle();
            }
            else if (_vip.StepVisit(_session.State.Time, hasServicePrompt, _day.Day,
                _story.HasReached(GameIds.MilestoneLinh) && !_story.HasMainScenes))
            {
                SaveWorld?.Invoke();
            }
        }

        public void Dispose()
        {
            _requests.Unregister<OpenTradeRequest>(HandleOpen);
            _requests.Unregister<EditTradeMenuRequest>(HandleEditMenu);
            _requests.Unregister<ReadyTradeRequest>(HandleReady);
            _requests.Unregister<VoteSkipEveningRequest>(HandleSkipVote);
            _requests.Unregister<BuyTraderOxygenRequest>(HandleBuyOxygen);
            _requests.Unregister<TakeProductRequest>(HandleTake);
            _requests.Unregister<PutProductRequest>(HandlePut);
            _requests.Unregister<StashProductRequest>(HandleStash);
            _requests.Unregister<DeliverProductRequest>(HandleDeliver);
            _requests.Unregister<AcceptServiceRequest>(HandleAccept);
            _requests.Unregister<DeclineServiceRequest>(HandleDecline);
            _requests.Unregister<SealLeakRequest>(HandleSeal);
            _requests.Unregister<PickModuleRequest>(HandlePick);
            _requests.Unregister<DisposeWasteRequest>(HandleDispose);
            _requests.Unregister<ResetDockRequest>(HandleReset);
            _requests.Unregister<SetTradeWorkRequest>(HandleWork);
            EventBus<WorldSavingEvent>.Unsubscribe(HandleWorldSaving);
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorldOpened);
            if (_session != null)
            {
                Presence?.Leave();
                ClearSession();
            }
            ClearSync();
        }

        private void HandleOpen(PlayerId sender, OpenTradeRequest request)
        {
            if (!IsCoop && _ready.Count == 0 && !IsSkipPending && IsMember(sender))
            {
                TryOpen(MenuPlanner.Normalize(request.Menu));
            }
        }

        private bool TryOpen(IReadOnlyList<MenuLine> menu)
        {
            var stage = NextStage;
            var plan = _planner.Plan(menu, stage);
            if (!CheckOpen().IsOk || !plan.Verdict.IsOk || !TryCommit(plan))
            {
                return false;
            }
            var state = new SessionState(_balance, _settings, _catalog, _layout, _data,
                _random(_day.Day), _serviceRandom(_day.Day), _professionRandom(_day.Day), stage)
            {
                HasInterpreter = _story.HasReached(GameIds.MilestoneLinh)
            };
            var players = _net().Players.Count;
            _isCoopSession = players > 1;
            _session = new TradeSession(state, menu, plan.FromStock, players, Rank);
            _sessionCrew = _net();
            _sessionCrew.PlayerLeft += HandlePortPlayerLeft;
            _sessionCrew.PlayerJoined += HandlePortPlayerJoined;
            _vip.StartSession(_sessionCrew.WorldSeed, state);
            _data.isSessionOpen = true;
            LastReport = null;
            Notice = default;
            SaveWorld?.Invoke();
            // Published before the walker enters, so whoever reacts by leaving the station goes first.
            EventBus<TradeStartedEvent>.Publish(new TradeStartedEvent());
            Presence?.Enter();
            return true;
        }

        private bool TryCommit(MenuPlan plan)
        {
            var items = new List<ItemAmount>(plan.FromStock);
            items.AddRange(plan.Materials);
            if (IsCoop || _ready.Count > 0)
            {
                var specimens = new List<Specimen>(plan.SpecimenIds.Count);
                foreach (var stored in _storage.Specimens)
                {
                    foreach (var id in plan.SpecimenIds)
                    {
                        if (stored.Id == id)
                        {
                            specimens.Add(stored);
                            break;
                        }
                    }
                }
                return specimens.Count == plan.SpecimenIds.Count && _storage.TryExchange(items, 0, specimens: specimens);
            }
            if (items.Count > 0 && !_storage.TryTake(items))
            {
                return false;
            }
            foreach (var id in plan.SpecimenIds)
            {
                _storage.TryTakeSpecimen(id, out _);
            }
            return true;
        }

        private void Settle()
        {
            var report = _session.Close();
            ClearSession();
            _vip.CloseSession();

            _storage.AddTally(report.Tally);
            foreach (var item in report.Leftover)
            {
                _storage.Add(item.ItemId, item.Quantity);
            }
            report.Day = _day.Day;
            report.ReputationBefore = _data.reputation;
            ChangeReputation(report.ReputationChange);
            _data.sessionsPlayed++;
            _data.isSessionOpen = false;
            report.ReputationAfter = _data.reputation;
            report.Rank = Rank;
            report.HighestRank = _data.highestRank;
            if (report.HasDisposedWaste)
            {
                _story.SetFlag(StoryFlags.WasteDisposed);
            }
            if (report.HasCooled)
            {
                _story.SetFlag(StoryFlags.FabricatorCooled);
            }
            LastReport = report;
            var hasLinh = _story.HasReached(GameIds.MilestoneLinh);
            var canIntroduce = hasLinh && !report.IsTemporary
                && _station.IsWorking(GameIds.RoomComms) && _station.IsWorking(GameIds.RoomPort);
            if (_vip.QueueScene(_day.Day, true, hasLinh, _story.HasBlockingVipScenes, canIntroduce))
            {
                _story.QueueVipScene(_vip.PendingSceneId);
            }

            Presence?.Leave();
            // Before the phase ends: the autosave that follows it must hold the settled numbers.
            _day.CompletePhase();
            EventBus<TradeEndedEvent>.Publish(
                new TradeEndedEvent(report.Tally, report.ReputationChange, report.OrdersDelivered > 0));
        }

        private void ChangeReputation(int amount)
        {
            _data.reputation = Math.Max(_balance.MinRp, _data.reputation + amount);
            _data.highestRank = Math.Max(_data.highestRank, Rank);
        }

        private void Discard()
        {
            ClearSession();
            _vip.CloseSession();
            Presence?.Leave();
            EventBus<TradeEndedEvent>.Publish(new TradeEndedEvent(0, 0, false));
        }

        private void HandlePortPlayerLeft(PlayerId player)
        {
            var keepProduct = !_sessionCrew.IsLeavingVoluntarily(player) && _session.Hand(player) != null;
            if (keepProduct)
            {
                _heldUntil[player] = _clock() + SeatBook.HoldSeconds;
            }
            _session.Release(player, keepProduct);
        }

        private void HandlePortPlayerJoined(PlayerId player)
        {
            if (_heldUntil.Remove(player, out var deadline) && _clock() > deadline)
            {
                _session.Release(player);
            }
        }

        private void ClearSession()
        {
            if (_sessionCrew != null)
            {
                _sessionCrew.PlayerLeft -= HandlePortPlayerLeft;
                _sessionCrew.PlayerJoined -= HandlePortPlayerJoined;
                _sessionCrew = null;
            }
            _heldUntil.Clear();
            _session = null;
        }

        // The evening is spent and the material stays lost (P-GDM-14).
        private void Abandon()
        {
            _isAbandonPending = false;
            _data.isSessionOpen = false;
            if (_day.Phase == DayPhase.Evening)
            {
                _day.CompletePhase();
            }
            Notice = new TextRef("trade.abandoned");
            EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(Notice, NoticeKind.Warning));
        }

        private void ReleaseGonePlayers()
        {
            _session.Participants(_carriers);
            var now = _clock();
            foreach (var player in _carriers)
            {
                if (!IsMember(player) && (!_heldUntil.TryGetValue(player, out var deadline) || now > deadline))
                {
                    _heldUntil.Remove(player);
                    _session.Release(player);
                }
            }
            if (_isCoopSession || IsCoop)
            {
                _session.CheckWorkers(IsInReach);
            }
        }

        private bool IsInReach(PlayerId sender, PortSpotKind kind, int index)
        {
            return _session != null && IsMember(sender) && (Presence == null || Presence.IsInReach(sender, kind, index));
        }

        private void HandleTake(PlayerId sender, TakeProductRequest request)
        {
            if (IsInReach(sender, PortSpotKind.Counter, request.CounterSlot))
            {
                _session.Take(sender, request.CounterSlot);
            }
        }

        private void HandlePut(PlayerId sender, PutProductRequest request)
        {
            if (IsInReach(sender, PortSpotKind.Counter, request.CounterSlot))
            {
                _session.Put(sender, request.CounterSlot);
            }
        }

        private void HandleStash(PlayerId sender, StashProductRequest request)
        {
            if (IsInReach(sender, PortSpotKind.Stash, 0))
            {
                _session.Stow(sender);
            }
        }

        private void HandleDeliver(PlayerId sender, DeliverProductRequest request)
        {
            if (IsInReach(sender, PortSpotKind.Dock, request.Dock)
                && (!IsCoop || (uint)request.Dock < (uint)_session.Docks.Count
                    && _session.Docks[request.Dock].Ship?.Order?.Id == request.OrderId))
            {
                _session.Deliver(sender, request.Dock);
            }
        }

        private void HandleAccept(PlayerId sender, AcceptServiceRequest request)
        {
            if (IsInReach(sender, PortSpotKind.Dock, request.Dock))
            {
                _session.Accept(request.Dock);
            }
        }

        private void HandleDecline(PlayerId sender, DeclineServiceRequest request)
        {
            if (IsInReach(sender, PortSpotKind.Dock, request.Dock))
            {
                _session.Decline(request.Dock);
            }
        }

        private void HandleSeal(PlayerId sender, SealLeakRequest request)
        {
            if (_session != null && IsMember(sender)
                && (Presence == null || Presence.IsLeakInReach(sender, request.Dock, request.Leak)))
            {
                _session.SealLeak(request.Dock, request.Leak);
            }
        }

        private void HandlePick(PlayerId sender, PickModuleRequest request)
        {
            if (IsInReachForModuleOrWaste(sender, PortSpotKind.Dock, request.Dock))
            {
                _session.PickModule(request.Dock, request.Module);
            }
        }

        private void HandleDispose(PlayerId sender, DisposeWasteRequest request)
        {
            if (IsInReachForModuleOrWaste(sender, PortSpotKind.Waste, 0))
            {
                _session.DisposeWaste();
            }
        }

        private bool IsInReachForModuleOrWaste(PlayerId sender, PortSpotKind kind, int index)
        {
            return _session != null && IsMember(sender) && StationDenial.IsAllowed(sender,
                Presence == null || Presence.IsInReachForModuleOrWaste(sender, kind, index)
                    ? Verdict.Ok : Verdict.No("gear.too-far"));
        }

        private void HandleReset(PlayerId sender, ResetDockRequest request)
        {
            if (IsInReach(sender, PortSpotKind.Dock, request.Dock))
            {
                _session.ResetDock(request.Dock);
            }
        }

        private void HandleWork(PlayerId sender, SetTradeWorkRequest request)
        {
            if (request.Work is TradeWork.WasteSound or TradeWork.HullSound)
            {
                HandleSoundHold(sender, request);
                return;
            }
            var kind = request.Work == TradeWork.Cooling ? PortSpotKind.Cooling : PortSpotKind.Dock;
            var index = request.Work == TradeWork.Cooling ? 0 : request.Dock;
            if (_session == null || !IsMember(sender) || request.Work is not (TradeWork.Cooling or TradeWork.Service))
            {
                return;
            }
            var validateWork = _isCoopSession || IsCoop;
            if (!request.IsActive || IsInReach(sender, kind, index)
                && (!validateWork || _session.CanStartWork(request.Work, index)))
            {
                var hasLeft = validateWork ? !IsInReach(sender, kind, index) : request.HasLeft;
                _session.SetWork(sender, request.Work, request.Dock, request.IsActive, hasLeft);
            }
        }

        private void HandleSoundHold(PlayerId sender, SetTradeWorkRequest request)
        {
            if (_session == null || !IsMember(sender) || sender == _net().LocalPlayer)
            {
                return;
            }
            var dock = request.Work == TradeWork.WasteSound ? 0 : request.Dock;
            var isActive = request.IsActive && (request.Work == TradeWork.WasteSound
                ? Presence?.IsInReachForModuleOrWaste(sender, PortSpotKind.Waste, 0) == true
                : (uint)dock < (uint)_session.Docks.Count
                    && _session.Docks[dock].Ship?.Service is { Kind: ServiceKind.Hull, State: ServiceState.Accepted }
                    && Presence?.IsInReach(sender, PortSpotKind.Dock, dock) == true);
            _session.SetSoundHold(sender, request.Work, dock, isActive);
        }

        private void HandleWorldSaving(WorldSavingEvent e)
        {
            _save.Set(TradeSaveData.Key, _data);
        }

        private void HandleWorldOpened(WorldOpenedEvent e)
        {
            if (_session != null)
            {
                Discard();
            }
            _data = _save.TryGet(TradeSaveData.Key, out TradeSaveData saved) ? saved : new TradeSaveData();
            _syncedVip = null;
            ResetPreparation();
            ClearSync();
            _vip.Restore(_data);
            LastReport = null;
            Notice = default;
            // Settled on the next step, after every module has restored its own section.
            _isAbandonPending = _data.isSessionOpen;
        }
    }
}
