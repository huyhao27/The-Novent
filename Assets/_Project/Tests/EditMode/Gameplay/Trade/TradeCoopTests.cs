using System;
using System.Collections.Generic;
using System.IO;
using Novent.Core.Session;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Trade;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Trade
{
    public sealed class TradeCoopTests
    {
        private const string Product = "CGO-101";
        private static readonly PlayerId s_guest = new(7);
        private CrewSession _net;
        private CrewWalkers _walkers;
        private TradeRig _host;
        private double _now;

        [SetUp]
        public void SetUp()
        {
            _net = new CrewSession(true);
            _walkers = new CrewWalkers();
            _now = 0d;
            _host = new TradeRig(_net, _walkers, clock: () => _now);
            _host.Stock("RES-101", 200);
            _host.Crew.Milestones.Add(GameIds.MilestoneFirstOrder);
            _host.Trade.Step(TradeRig.Step);
        }

        [TearDown]
        public void TearDown() => _host.Dispose();

        [Test]
        public void Snapshot_LateClientGetsLiveSessionAndBothHands_AndRoundTrips()
        {
            Open();
            Assert.That(_host.RunUntil(() => _host.Session.JobProductKey != null), Is.True);
            _host.Session.State.Hands.Add(PlayerId.Local, Product);
            _host.Session.State.Hands.Add(s_guest, Product);
            _host.Session.State.Waste = 1;
            _host.Session.State.Docks[1].NeedsReset = true;
            using var client = new TradeRig(new CrewSession(false), clearEvents: false);
            var data = Write(_host.Trade);

            Read(client.Trade, data);
            client.Trade.Step(4f);

            Assert.That(client.Session.Time, Is.EqualTo(_host.Session.Time));
            Assert.That(client.Session.JobProductKey, Is.EqualTo(Product));
            Assert.That(client.Session.JobProgress, Is.EqualTo(_host.Session.JobProgress));
            Assert.That(client.Session.Orders[0].Patience, Is.EqualTo(_host.Session.Orders[0].Patience));
            Assert.That(client.Session.Docks[1].NeedsReset, Is.True);
            Assert.That(client.Session.Hand(PlayerId.Local), Is.EqualTo(Product));
            Assert.That(client.Session.Hand(s_guest), Is.EqualTo(Product));
            CollectionAssert.AreEqual(data, Write(client.Trade));
        }

        [Test]
        public void Take_RemoteOutsidePortOrTooFar_IsDeniedAndSameStepHasOneWinner()
        {
            Open();
            Assert.That(_host.RunUntil(() => _host.Session.Counter[0] != null), Is.True);
            var target = _host.Trade.Layout.Counter(0);
            var request = new TakeProductRequest { CounterSlot = 0 };
            _walkers.Move(target, GameScene.Station);
            SendGuest(request);
            Assert.That(_host.Session.Counter[0], Is.EqualTo(Product));
            _walkers.Move(_host.Trade.Layout.Dock(1));
            SendGuest(request);
            Assert.That(_host.Session.Counter[0], Is.EqualTo(Product));
            _walkers.Move(target);
            _host.StandAt(target);

            SendGuest(request);
            _host.Requests.Send(request);

            Assert.That(_host.Session.Counter[0], Is.Null);
            Assert.That(_host.Session.Hand(s_guest), Is.EqualTo(Product));
            Assert.That(_host.Session.Hand(PlayerId.Local), Is.Null);
        }

        [Test]
        public void Deliver_TwoHandsAtSameDockInOneStep_PaysOneAndKeepsOtherProduct()
        {
            Open();
            Assert.That(_host.RunUntil(() => _host.Session.Counter[0] != null), Is.True);
            var order = _host.Session.Orders[0];
            var dock = order.Dock;
            _host.Session.State.Hands.Add(PlayerId.Local, Product);
            _host.Session.State.Hands.Add(s_guest, Product);
            var target = _host.Trade.Layout.Dock(dock);
            _host.StandAt(target);
            _walkers.Move(target);
            var request = new DeliverProductRequest { Dock = dock, OrderId = order.Id };

            SendGuest(request);
            var earned = _host.Session.Stats.Tally;
            _host.Requests.Send(request);
            SendGuest(request);

            Assert.That(earned, Is.Positive);
            Assert.That(_host.Session.Stats.Tally, Is.EqualTo(earned));
            Assert.That(_host.Session.Stats.OrdersDelivered, Is.EqualTo(1));
            Assert.That(_host.Session.Hand(s_guest), Is.Null);
            Assert.That(_host.Session.Hand(PlayerId.Local), Is.EqualTo(Product));
        }

        [Test]
        public void Service_TwoPlayersSameStep_OnlyFirstDecisionAndOneRewardCount()
        {
            _host.Crew.Flags.Add(StoryFlags.WasteDisposed);
            _host.Crew.Flags.Add(StoryFlags.FabricatorCooled);
            Open();
            Assert.That(_host.RunUntil(() => _host.Session.Orders.Count > 0), Is.True);
            var dock = _host.Session.Orders[0].Dock;
            var ship = _host.Session.State.Docks[dock].Ship;
            ship.Service = new ShipService(ServiceKind.Diagnosis, ServiceTiming.BeforeDelivery, 10d,
                _host.Session.State.History) { State = ServiceState.Offered, FaultyModule = 1 };
            var target = _host.Trade.Layout.Dock(dock);
            _host.StandAt(target);
            _walkers.Move(target);

            SendGuest(new AcceptServiceRequest { Dock = dock });
            _host.Requests.Send(new DeclineServiceRequest { Dock = dock });
            Assert.That(ship.Service.State, Is.EqualTo(ServiceState.Accepted));
            Assert.That(_host.Session.Stats.ServicesAccepted, Is.EqualTo(1));

            var pick = new PickModuleRequest { Dock = dock, Module = 1 };
            SendGuest(pick);
            _host.Requests.Send(pick);
            Assert.That(_host.Session.Stats.ServicesDone, Is.EqualTo(1));
            Assert.That(_host.Session.Stats.ServicePay, Is.EqualTo(_host.Trade.Balance.ServiceReward));
        }

        [Test]
        public void Ready_MenuEditClearsReadyAndAllCrewMustBeOnStation()
        {
            Edit(2, true);
            VoteReady(true);
            Assert.That(_host.Trade.ReadyCount, Is.EqualTo(1));
            var stale = Ready();
            Edit(3, false);
            _host.Requests.Send(stale);
            Assert.That(_host.Trade.ReadyCount, Is.Zero);
            Assert.That(_host.Trade.Draft[0].Quantity, Is.EqualTo(3));
            _host.Trade.IsAtStation = player => player != s_guest;
            VoteReady(false);
            VoteReady(true);
            Assert.That(_host.Trade.Session, Is.Null);
            _host.Trade.IsAtStation = _ => true;
            VoteReady(true);
            Assert.That(_host.Session.Menu[0].Limit, Is.EqualTo(3));
        }

        [Test]
        public void Skip_VetoClearsVote_AndOnlyFreshUnanimousVoteEndsEvening()
        {
            var oldVote = Skip(true);
            _host.Requests.Send(oldVote);
            Assert.That(_host.Trade.IsSkipPending, Is.True);
            Assert.That(_host.Crew.Phase, Is.EqualTo(DayPhase.Evening));
            SendGuest(Skip(false));
            Assert.That(_host.Trade.IsSkipPending, Is.False);
            SendGuest(oldVote);
            Assert.That(_host.Crew.Phase, Is.EqualTo(DayPhase.Evening));
            SendGuest(Skip(true));
            _host.Requests.Send(Skip(true));
            Assert.That(_host.Crew.Phase, Is.EqualTo(DayPhase.Sleep));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Sleep_OnlyOnlinePlayersAtTheirBedsCanAdvanceTheDay(bool guestLeaves)
        {
            _host.Crew.CompletePhase();
            var day = _host.Crew.Day;
            var vote = new VoteSkipEveningRequest { Day = day, IsYes = true, IsSleep = true };
            _host.Trade.CanReachBed = player => player != s_guest;
            _host.Requests.Send(vote);
            SendGuest(vote);

            Assert.That(_host.Trade.IsReadyToSleep, Is.True);
            Assert.That(_host.Crew.Day, Is.EqualTo(day));

            if (guestLeaves)
            {
                _net.RemoveGuest();
                Assert.That(((ISimulationSystem)_host.Trade).IsRunning, Is.True);
                _host.Trade.Step(TradeRig.Step);
            }
            else
            {
                _host.Trade.CanReachBed = _ => true;
                var cancel = vote;
                cancel.IsYes = false;
                _host.Requests.Send(cancel);

                SendGuest(vote);
                Assert.That(_host.Crew.Day, Is.EqualTo(day));

                _host.Requests.Send(vote);
            }

            Assert.That(_host.Crew.Day, Is.EqualTo(day + 1));
            Assert.That(_host.Crew.Phase, Is.EqualTo(DayPhase.Morning));
        }

        [Test]
        public void Open_SoloAndDuoUseTableDemandAndSameProductPriceAndCraftTime()
        {
            Open();
            var duo = _host.Session;
            using var solo = new TradeRig(clearEvents: false);
            solo.Stock("RES-101", 200);
            solo.OpenNormal(TradeRig.Line(Product, 3));
            Assert.That(solo.Session.PotentialArrivals, Is.EqualTo(25));
            Assert.That(duo.PotentialArrivals, Is.EqualTo(34));
            Assert.That(duo.State.Menu[0].Product.Price, Is.EqualTo(solo.Session.State.Menu[0].Product.Price));
            Assert.That(duo.State.Menu[0].Product.Seconds, Is.EqualTo(solo.Session.State.Menu[0].Product.Seconds));

            _net.RemoveGuest();
            _host.Trade.Step(TradeRig.Step);
            Assert.That(_host.Session.PotentialArrivals, Is.EqualTo(34));
        }

        [Test]
        public void Disconnect_CarriedProductGoesToStashWhenCounterFullAndSessionContinues()
        {
            Open();
            var session = _host.Session;
            Array.Fill(session.State.Counter, Product);
            session.State.Hands.Add(s_guest, Product);
            var time = session.Time;

            _net.RemoveGuest();
            _now = SeatBook.HoldSeconds;
            _host.Trade.Step(TradeRig.Step);
            Assert.That(session.Hand(s_guest), Is.EqualTo(Product));
            Assert.That(session.Stash.ContainsKey(Product), Is.False);

            _now += TradeRig.Step;
            _host.Trade.Step(TradeRig.Step);
            _host.Trade.Step(TradeRig.Step);

            Assert.That(_host.Session, Is.SameAs(session));
            Assert.That(session.Time, Is.GreaterThan(time));
            Assert.That(session.Hand(s_guest), Is.Null);
            Assert.That(session.Stash[Product], Is.EqualTo(1));
            CollectionAssert.AllItemsAreNotNull(session.Counter);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Rejoin_BeforeOrAfterSeatHold_OnlyEarlyGuestKeepsProduct(bool isLate)
        {
            Open();
            var session = _host.Session;
            session.State.Hands.Add(s_guest, Product);

            _net.RemoveGuest();
            _host.Trade.Step(TradeRig.Step);
            _now = SeatBook.HoldSeconds + (isLate ? TradeRig.Step : -TradeRig.Step);
            _net.AddGuest();
            _host.Trade.Step(TradeRig.Step);

            Assert.That(session.Hand(s_guest), Is.EqualTo(isLate ? null : Product));
            Assert.That(session.Counter[0], Is.EqualTo(isLate ? Product : null));
            Assert.That(session.Counter[1], Is.Null);
            Assert.That(session.Stash.ContainsKey(Product), Is.False);
        }

        [Test]
        public void LeaveVoluntarily_ReturnsProductImmediately()
        {
            Open();
            var session = _host.Session;
            session.State.Hands.Add(s_guest, Product);

            _net.RemoveGuest(isVoluntary: true);

            Assert.That(session.Hand(s_guest), Is.Null);
            Assert.That(session.Counter[0], Is.EqualTo(Product));
        }

        [Test]
        public void Settle_DuringSeatHold_ReturnsProductToStorage()
        {
            Open();
            var session = _host.Session;
            session.State.Hands.Add(s_guest, Product);
            _net.RemoveGuest();

            session.State.Time = session.State.Duration;
            _host.Trade.Step(TradeRig.Step);
            Assert.That(_host.Session, Is.Null);
            Assert.That(_host.Storage.Count(Product), Is.EqualTo(1));

            _now = SeatBook.HoldSeconds + TradeRig.Step;
            _net.AddGuest();
            _host.Trade.Step(TradeRig.Step);
            Assert.That(_host.Storage.Count(Product), Is.EqualTo(1));
        }

        [Test]
        public void Disconnect_HostAlreadyReady_OpensWithRemainingCrew()
        {
            Edit(3, false);
            VoteReady(false);
            Assert.That(_host.Trade.Session, Is.Null);
            _net.RemoveGuest();

            Assert.That(((ISimulationSystem)_host.Trade).IsRunning, Is.True);
            _host.Trade.Step(TradeRig.Step);

            Assert.That(_host.Session.PotentialArrivals, Is.EqualTo(25));
        }

        [Test]
        public void Settle_BothReportsMatch_WalletSettlesOnce_AndTwoOxygenPurchasesSpendOnce()
        {
            _host.Crew.ArePortRoomsWorking = false;
            Open();
            Assert.That(_host.RunUntil(() => _host.Session.Counter[0] != null), Is.True);
            var first = _host.Session.Orders[0];
            _walkers.Move(_host.Trade.Layout.Counter(0));
            SendGuest(new TakeProductRequest { CounterSlot = 0 });
            _walkers.Move(_host.Trade.Layout.Dock(first.Dock));
            SendGuest(new DeliverProductRequest { Dock = first.Dock, OrderId = first.Id });
            var earned = _host.Session.Stats.Tally;
            var live = Write(_host.Trade);
            Assert.That(_host.RunUntil(() => _host.Trade.Session == null), Is.True);
            _host.Trade.Step(TradeRig.Step);
            Assert.That(earned, Is.Positive);
            Assert.That(_host.Storage.Tally, Is.EqualTo(earned));
            Assert.That(_host.Ended.Count, Is.EqualTo(1));

            using var client = new TradeRig(new CrewSession(false), clearEvents: false);
            var report = Write(_host.Trade);
            Read(client.Trade, live);
            Read(client.Trade, report);
            Read(client.Trade, report);
            Assert.That(client.Trade.LastReport.Tally, Is.EqualTo(earned));
            Assert.That(client.Ended.Count, Is.EqualTo(1));
            Assert.That(client.Storage.Tally, Is.Zero);
            CollectionAssert.AreEqual(report, Write(client.Trade));

            _host.Storage.AddTally(1000);
            Assert.That(_host.Trade.CheckTraderOxygen(out var price).IsOk, Is.True);
            var request = new BuyTraderOxygenRequest { Day = _host.Crew.Day, OxygenSold = 0 };
            SendGuest(request);
            _host.Requests.Send(request);
            Assert.That(_host.Storage.Count(GameIds.OxygenBottle), Is.EqualTo(1));
            Assert.That(_host.Storage.Tally, Is.EqualTo(earned + 1000 - price));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Snapshot_JoinAfterSettlement_StoresReportSilently(bool isRejoining)
        {
            Open();
            var live = Write(_host.Trade);
            Assert.That(_host.RunUntil(() => _host.Trade.Session == null), Is.True);
            using var client = new TradeRig(new CrewSession(false), clearEvents: false);
            if (isRejoining)
            {
                Read(client.Trade, live);
                client.Trade.Step(TradeRig.Step);
                client.Trade.ClearSync();
            }

            var report = Write(_host.Trade);
            Read(client.Trade, report);
            Read(client.Trade, report);

            Assert.That(client.Trade.LastReport.Day, Is.EqualTo(_host.Trade.LastReport.Day));
            Assert.That(client.Ended, Is.Empty);
        }

        [Test]
        public void Snapshot_DisplayAdvancesAndClamps_ThenUsesNewSnapshot()
        {
            Open();
            Assert.That(_host.RunUntil(() => _host.Session.JobProductKey != null), Is.True);
            var live = _host.Session;
            using var client = new TradeRig(new CrewSession(false), clearEvents: false);
            Read(client.Trade, Write(_host.Trade));
            _host.Trade.Step(TradeRig.Step);
            var ship = live.State.Docks[live.Orders[0].Dock].Ship;
            ship.Order.Left = 0.01;
            Read(client.Trade, Write(_host.Trade));

            var replica = client.Session;
            client.Trade.Step(TradeRig.Step);
            Assert.That(replica.DisplayTime, Is.GreaterThan(replica.Time));
            Assert.That(replica.DisplayJobProgress, Is.GreaterThan(replica.JobProgress).And.LessThanOrEqualTo(1f));
            Assert.That(replica.Orders[0].DisplayPatience, Is.Zero);
            Assert.That(replica.Orders[0].Patience, Is.Positive);
            Assert.That(client.Ended, Is.Empty);

            live.State.Time = live.Duration - 0.01;
            Read(client.Trade, Write(_host.Trade));
            Assert.That(client.Session.DisplayTime, Is.EqualTo(live.Time));
            client.Trade.Step(TradeRig.Step);
            Assert.That(client.Session.DisplayTime, Is.EqualTo(live.Duration));
            Assert.That(client.Ended, Is.Empty);
            CollectionAssert.AreEqual(Write(_host.Trade), Write(client.Trade));
        }

        [Test]
        public void SoundHold_GuestWastePressIsTrackedWithoutDisposingWaste()
        {
            Open();
            _walkers.Move(_host.Trade.Layout.Waste);
            _host.Session.State.Waste = 1;
            SendGuest(new SetTradeWorkRequest { Work = TradeWork.WasteSound, IsActive = true });

            Assert.That(_host.Session.IsWorkingAt(TradeWork.WasteSound), Is.True);
            Assert.That(_host.Session.Waste, Is.EqualTo(1f));

            _net.RemoveGuest();
            _host.Trade.Step(TradeRig.Step);

            Assert.That(_host.Session.IsWorkingAt(TradeWork.WasteSound), Is.False);
            Assert.That(_host.Session.Waste, Is.EqualTo(1f));
        }

        private void Open()
        {
            Edit(3, false);
            VoteReady(false);
            VoteReady(true);
            Assert.That(_host.Trade.Session, Is.Not.Null);
        }

        private void Edit(int quantity, bool guest)
        {
            var request = new EditTradeMenuRequest
            {
                Day = _host.Crew.Day, Revision = _host.Trade.MenuRevision, Menu = new[] { TradeRig.Line(Product, quantity) }
            };
            if (guest)
            {
                SendGuest(request);
            }
            else
            {
                _host.Requests.Send(request);
            }
        }

        private ReadyTradeRequest Ready() =>
            new() { Day = _host.Crew.Day, Revision = _host.Trade.MenuRevision, IsReady = true };

        private VoteSkipEveningRequest Skip(bool yes) =>
            new() { Day = _host.Crew.Day, Revision = _host.Trade.SkipRevision, IsYes = yes };

        private void VoteReady(bool guest)
        {
            if (guest)
            {
                SendGuest(Ready());
            }
            else
            {
                _host.Requests.Send(Ready());
            }
        }

        private void SendGuest<T>(T request) where T : struct =>
            _host.Requests.DeliverJson(s_guest, typeof(T).FullName, JsonUtility.ToJson(request));

        private static byte[] Write(ISyncedTrade trade)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            trade.WriteSync(writer);
            return stream.ToArray();
        }

        private static void Read(ISyncedTrade trade, byte[] data)
        {
            using var reader = new BinaryReader(new MemoryStream(data));
            trade.ReadSync(reader);
            Assert.That(reader.BaseStream.Position, Is.EqualTo(data.Length));
        }

        private sealed class CrewSession : INetSession
        {
            private readonly List<PlayerId> _players = new() { PlayerId.Local, s_guest };

            public CrewSession(bool isHost) => IsHost = isHost;

            public bool IsHost { get; }
            public PlayerId LocalPlayer => IsHost ? PlayerId.Local : s_guest;
            public IReadOnlyList<PlayerId> Players => _players;
            public int WorldSeed => 7;
            public event Action<PlayerId> PlayerJoined;
            public event Action<PlayerId> PlayerLeft;

            private bool _isVoluntary;

            public bool IsLeavingVoluntarily(PlayerId player) => player == s_guest && _isVoluntary;

            public void RemoveGuest(bool isVoluntary = false)
            {
                _isVoluntary = isVoluntary;
                _players.Remove(s_guest);
                PlayerLeft?.Invoke(s_guest);
                _isVoluntary = false;
            }

            public void AddGuest()
            {
                _players.Add(s_guest);
                PlayerJoined?.Invoke(s_guest);
            }
        }

        private sealed class CrewWalkers : IRemoteWalkers
        {
            private readonly RemoteWalker _remote = new(s_guest);
            public IReadOnlyList<IRemoteWalker> All { get; }

            public CrewWalkers() => All = new[] { _remote };

            public void Move(Vector2 position, GameScene scene = GameScene.Port) =>
                _remote.Hear(new CrewSample { Position = position, Place = scene.ToString() });
        }
    }
}
