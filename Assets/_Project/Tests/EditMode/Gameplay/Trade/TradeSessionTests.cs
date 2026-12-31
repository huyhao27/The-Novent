using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Trade;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Trade
{
    public sealed class TradeSessionTests
    {
        private TradeRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new TradeRig();
            _rig.Stock("RES-101", 200);
            _rig.Stock("RES-103", 100);
            _rig.Stock("RES-105", 100);
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        private bool HasOrder => _rig.Session.Orders.Count > 0;

        private bool IsFirstOrderReady
        {
            get
            {
                if (!HasOrder)
                {
                    return false;
                }
                foreach (var key in _rig.Session.Counter)
                {
                    if (key == _rig.Session.Orders[0].ProductKey)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        [Test]
        public void Open_WhenRoomsAreBrokenOrNotEvening_IsRefused()
        {
            _rig.Crew.IsMoored = false;
            Assert.AreEqual("trade.open.rooms", _rig.Trade.CheckOpen().Reason.Key);
            _rig.Crew.IsMoored = true;
            _rig.Crew.Set(1, DayPhase.Morning);
            Assert.AreEqual("trade.open.notEvening", _rig.Trade.CheckOpen().Reason.Key);

            _rig.OpenTutorial();

            Assert.IsNull(_rig.Trade.Session);
        }

        [Test]
        public void TemporaryPort_SellsOnOneDockUntilSoldOutWithoutReputation()
        {
            _rig.Stock("RES-101", 12);
            OpenTemporary(3);

            Assert.AreEqual(TradeStage.Temporary, _rig.Session.Stage);
            Assert.AreEqual(180f, _rig.Session.Duration);
            Assert.IsTrue(_rig.Session.State.Docks[0].IsClosed);
            Assert.IsTrue(_rig.Session.State.Docks[1].IsClosed);

            var ships = new List<string>();
            var ids = new HashSet<int>();
            for (var order = 0; order < 3; order++)
            {
                Assert.IsTrue(_rig.RunUntil(() => IsFirstOrderReady));
                var ship = _rig.Session.State.Docks[2].Ship;
                Assert.IsTrue(ids.Add(ship.Id));
                ships.Add(ship.TypeId);
                _rig.DeliverFirst();
            }
            var session = _rig.Session;
            _rig.RunUntil(() => _rig.Trade.Session == null, 20f);

            CollectionAssert.AreEqual(new[] { "TA01", "TA02", "TA02" }, ships);
            Assert.IsNull(_rig.Trade.Session);
            Assert.Less(session.Time, 180f);
            Assert.AreEqual(0, _rig.Trade.Reputation);
            Assert.AreEqual(3, _rig.Trade.LastReport.OrdersDelivered);
            Assert.IsTrue(_rig.Trade.LastReport.IsTemporary);
        }

        [Test]
        public void TemporaryPort_NothingDelivered_ClosesAtThreeMinutes()
        {
            _rig.Stock("RES-101", 12);
            OpenTemporary(3);

            _rig.Run(179f);
            Assert.IsNotNull(_rig.Trade.Session);
            _rig.Run(2f);

            Assert.IsNull(_rig.Trade.Session);
            Assert.AreEqual(0, _rig.Trade.Reputation);
        }

        [Test]
        public void TemporaryPort_OtherProductOrFourPortions_IsRefused()
        {
            _rig.Stock("RES-101", 40);
            _rig.Stock("CGO-115", 1);
            _rig.Crew.ArePortRoomsWorking = false;
            _rig.Crew.Milestones.Add(GameIds.MilestoneFirstOrder);

            _rig.Open(TradeRig.Line("CGO-101", 4));
            _rig.Open(TradeRig.Line("CGO-115", 1));

            Assert.IsNull(_rig.Trade.Session);
        }

        // The workshop is the next task: its 8 hull scraps stay in storage.
        [TestCase(8, 0)]
        [TestCase(16, 2)]
        [TestCase(200, 3)]
        public void TemporaryPort_SuggestsOnlyWhatTheNextTaskCanSpare(int scraps, int portions)
        {
            _rig.Crew.ArePortRoomsWorking = false;
            var held = _rig.Storage.Count("RES-101");
            if (held < scraps)
            {
                _rig.Stock("RES-101", scraps - held);
            }
            else if (held > scraps)
            {
                _rig.Storage.TryTake(new[] { new ItemAmount("RES-101", held - scraps) });
            }

            Assert.AreEqual(portions, _rig.Trade.SuggestedPortions);
        }

        [Test]
        public void TemporaryPort_Closed_TraderSellsOneOxygenBottle()
        {
            _rig.Stock("RES-101", 12);
            OpenTemporary(1);
            Assert.IsTrue(_rig.RunUntil(() => IsFirstOrderReady));
            _rig.DeliverFirst();
            _rig.RunUntil(() => _rig.Trade.Session == null, 20f);
            _rig.Storage.AddTally(100);
            var tally = _rig.Storage.Tally;
            _rig.Crew.Set(3, DayPhase.Sleep);

            Assert.IsTrue(_rig.Trade.CheckTraderOxygen(out var price).IsOk);
            _rig.Requests.Send(new BuyTraderOxygenRequest());
            _rig.Requests.Send(new BuyTraderOxygenRequest());

            Assert.AreEqual(35, price);
            Assert.AreEqual(tally - 35, _rig.Storage.Tally);
            Assert.AreEqual(1, _rig.Storage.Count(GameIds.OxygenBottle));
            Assert.AreEqual("trade.oxygen.sold", _rig.Trade.CheckTraderOxygen(out _).Reason.Key);
        }

        private void OpenTemporary(int portions)
        {
            _rig.Crew.ArePortRoomsWorking = false;
            _rig.OpenNormal(TradeRig.Line("CGO-101", portions));
        }

        [Test]
        public void Open_WhenStationActionsAreBlocked_IsRefusedWithTheirReason()
        {
            _rig.Trade.CheckInside = () => Verdict.No("station.choose-first");
            Assert.AreEqual("station.choose-first", _rig.Trade.CheckOpen().Reason.Key);

            _rig.OpenTutorial();

            Assert.IsNull(_rig.Trade.Session);
        }

        [Test]
        public void Deliver_FreshOrder_PaysPriceTipAndFastReputation()
        {
            _rig.OpenNormal(TradeRig.Line("CGO-101", 20));
            Assert.IsTrue(_rig.RunUntil(() => IsFirstOrderReady));

            _rig.DeliverFirst();

            var stats = _rig.Session.Stats;
            Assert.AreEqual(35, stats.Goods);
            Assert.That(stats.Tips, Is.InRange(6, 9));
            Assert.AreEqual(3, stats.ReputationChange);
            Assert.AreEqual(1, _rig.Session.Menu[0].Sold);
        }

        [Test]
        public void Deliver_CorrectProduct_RepairsTheShipAndLeavesAfterOneSecond()
        {
            _rig.OpenNormal(TradeRig.Line("CGO-101", 1));
            Assert.IsTrue(_rig.RunUntil(() => IsFirstOrderReady));
            var dock = _rig.Session.Docks[_rig.Session.Orders[0].Dock];
            var ship = dock.Ship;
            Assert.IsFalse(ship.IsRepaired);

            _rig.DeliverFirst();

            Assert.IsTrue(ship.IsRepaired);
            Assert.AreEqual(ShipState.Served, ship.State);
            Assert.AreEqual(1f, ship.TimeLeft);
            _rig.Session.Step(0.99f);
            Assert.AreSame(ship, dock.Ship);
            Assert.AreEqual(ShipState.Served, ship.State);
            _rig.Session.Step(0.01f);
            Assert.AreEqual(ShipState.Undocking, ship.State);
            Assert.IsTrue(ship.IsRepaired);
        }

        [TestCase("CGO-101", 0d, "TA01", null)]
        [TestCase("CGO-101", 0.4d, "TA02", "keo-xac")]
        [TestCase("CGO-101", 0.9d, "TA02", "ca-nha")]
        [TestCase("CGO-115", 0d, "TA01", null)]
        [TestCase("CGO-115", 0.4d, "TA02", "keo-xac")]
        [TestCase("CGO-115", 0.9d, "TA02", "nhat-vun")]
        [TestCase("CGO-116", 0d, "TA02", "deo-bang")]
        [TestCase("CGO-116", 0.9d, "TA02", "nhat-vun")]
        [TestCase("CGO-161:1", 0d, "TA01", null)]
        [TestCase("CGO-161:0", 0.9d, "TA02", "ca-nha")]
        [TestCase("CGO-162:0", 0d, "TA02", "keo-xac")]
        [TestCase("CGO-162:0", 0.9d, "TA02", "deo-bang")]
        [TestCase("CGO-163:0", 0d, "TA02", "deo-bang")]
        [TestCase("CGO-163:0", 0.9d, "TA02", "ca-nha")]
        [TestCase("CGO-164:0", 0d, "TA02", "deo-bang")]
        [TestCase("CGO-164:0", 0.9d, "TA02", "nhat-vun")]
        public void Docking_ReservedProduct_UsesWebProfileOrder(string key, double draw, string type, string profession)
        {
            _rig.Stock(key, 1);
            _rig.ProfessionRandom.Next = draw;
            _rig.OpenNormal(TradeRig.Line(key, 1));
            var dock = _rig.Session.Docks[0];

            Assert.IsTrue(_rig.RunUntil(() => dock.Ship?.State == ShipState.Docking));

            Assert.AreEqual(type, dock.Ship.TypeId);
            Assert.AreEqual(profession, dock.Ship.ProfessionId);
            Assert.AreEqual(1, _rig.Session.Menu[0].Reserved);
            Assert.IsEmpty(_rig.Session.Orders);
        }

        [Test]
        public void Docking_TwoShipsCalledInTheSameStep_OnlyOneIsTikko()
        {
            _rig.OpenNormal(TradeRig.Line("CGO-101", 2));
            _rig.ProfessionRandom.Next = 0d;
            var session = _rig.Session;
            session.State.Queue.Add(new Ship(1, "TA01"));
            session.State.Queue.Add(new Ship(2, "TA02"));

            session.Step(TradeRig.Step);

            Assert.AreEqual(ShipState.Docking, session.Docks[0].Ship.State);
            Assert.AreEqual("TA01", session.Docks[0].Ship.TypeId);
            Assert.AreEqual(ShipState.Docking, session.Docks[1].Ship.State);
            Assert.AreEqual("TA02", session.Docks[1].Ship.TypeId);
            Assert.AreEqual("keo-xac", session.Docks[1].Ship.ProfessionId);
        }

        [Test]
        public void Close_ShipStillDocking_ReturnsItsReservationWithoutFailingAnOrder()
        {
            _rig.OpenNormal(TradeRig.Line("CGO-101", 1));
            var session = _rig.Session;
            session.State.Queue.Add(new Ship(1, "TA01"));
            session.State.Queue.Add(new Ship(2, "TA02"));
            session.Step(TradeRig.Step);
            Assert.AreEqual(ShipState.Docking, session.Docks[0].Ship.State);
            Assert.IsNull(session.Docks[1].Ship);
            Assert.AreEqual(1, session.Menu[0].Reserved);

            var report = session.Close();

            Assert.AreEqual(0, session.Menu[0].Reserved);
            Assert.AreEqual(1, session.Menu[0].Remaining);
            Assert.AreEqual(0, report.OrdersTaken);
            Assert.AreEqual(0, report.ReputationChange);
        }

        [Test]
        public void Deliver_WrongProduct_KeepsItInHandWithoutPenalty()
        {
            _rig.OpenNormal(TradeRig.Line("CGO-101", 20), TradeRig.Line("CGO-116", 1));
            _rig.Random.Next = 0d;
            Assert.IsTrue(_rig.RunUntil(() => IsFirstOrderReady));
            var order = _rig.Session.Orders[0];
            var player = _rig.Walker.Owner;
            _rig.StandAt(_rig.Trade.Layout.Counter(0));
            _rig.Requests.Send(new TakeProductRequest { CounterSlot = 0 });
            var held = _rig.Session.Hand(player);

            var other = (order.Dock + 1) % 3;
            _rig.StandAt(_rig.Trade.Layout.Dock(other));
            _rig.RunUntil(() => _rig.Session.Docks[other].Ship?.Order != null);
            var wanted = _rig.Session.Docks[other].Ship.Order.ProductKey;
            _rig.Requests.Send(new DeliverProductRequest { Dock = other });

            Assert.AreEqual(wanted == held ? null : held, _rig.Session.Hand(player));
            Assert.That(_rig.Session.Stats.ReputationChange, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void Request_FromOutOfReach_IsIgnored()
        {
            _rig.OpenNormal(TradeRig.Line("CGO-101", 20));
            Assert.IsTrue(_rig.RunUntil(() => IsFirstOrderReady));
            _rig.StandAt(_rig.Trade.Layout.Dock(1));

            _rig.Requests.Send(new TakeProductRequest { CounterSlot = 0 });

            Assert.IsNull(_rig.Session.Hand(_rig.Walker.Owner));
        }

        [Test]
        public void Patience_RunningOut_FailsTheOrderAndFreesTheSlot()
        {
            _rig.OpenNormal(TradeRig.Line("CGO-101", 20));
            _rig.RunUntil(() => HasOrder);
            var first = _rig.Session.Orders[0];
            var ship = _rig.Session.Docks[first.Dock].Ship;
            Assert.AreEqual(45f, first.PatienceMax, 1e-3f);

            _rig.RunUntil(() => _rig.Session.Stats.ReputationChange < 0, 50f);

            Assert.AreEqual(-4, _rig.Session.Stats.ReputationChange);
            Assert.AreEqual(ShipState.Undocking, ship.State);
            Assert.IsFalse(ship.IsRepaired);
            CollectionAssert.DoesNotContain(_rig.Session.Orders, first);
            var called = 0;
            foreach (var dock in _rig.Session.Docks)
            {
                called += dock.Ship?.State == ShipState.Docking ? 1 : 0;
            }
            Assert.AreEqual(_rig.Session.Orders.Count + called, _rig.Session.Menu[0].Reserved);
        }

        [Test]
        public void Patience_InTutorial_StartsOverUntilTheTimeRunsOut()
        {
            _rig.OpenTutorial();
            _rig.RunUntil(() => HasOrder);
            var first = _rig.Session.Orders[0];

            _rig.Run(100f);

            Assert.AreSame(first, _rig.Session.Orders[0]);
            Assert.AreEqual(0, _rig.Session.Stats.ReputationChange);
            Assert.AreEqual("TA01", _rig.Session.Docks[first.Dock].Ship.TypeId);
            _rig.Run(201f);
            Assert.IsNull(_rig.Trade.Session);
            Assert.AreEqual(0, _rig.Trade.LastReport.ReputationChange);
            Assert.IsFalse(_rig.Ended[0].IsOrderDelivered);
            Assert.AreEqual(TradeStage.Tutorial, _rig.Trade.NextStage);
        }

        [Test]
        public void Tutorial_Delivered_ClosesEarlyAndPaysNoTip()
        {
            _rig.OpenTutorial();
            Assert.IsTrue(_rig.RunUntil(() => IsFirstOrderReady));

            _rig.DeliverFirst();
            _rig.RunUntil(() => _rig.Trade.Session == null, 10f);

            Assert.IsNull(_rig.Trade.Session);
            Assert.AreEqual(35, _rig.Storage.Tally);
            Assert.IsTrue(_rig.Ended[0].IsOrderDelivered);
            Assert.AreEqual(DayPhase.Sleep, _rig.Crew.Phase);
            Assert.AreEqual(0, _rig.Trade.Reputation);
            Assert.IsEmpty(_rig.Crew.Milestones);
            Assert.AreEqual(196, _rig.Storage.Count("RES-101"));
        }

        [TestCase(false, 5f)]
        [TestCase(true, 1f)]
        public void Tutorial_Delivered_ShipStaysForItsPicturesAndTheClockWaits(bool hasLinh, float stay)
        {
            if (hasLinh)
            {
                _rig.Crew.Milestones.Add(GameIds.MilestoneLinh);
            }
            _rig.OpenTutorial();
            Assert.IsTrue(_rig.RunUntil(() => IsFirstOrderReady));
            _rig.DeliverFirst();
            var ship = _rig.Session.Docks[2].Ship;
            Assert.AreEqual(ShipState.Served, ship.State);
            Assert.AreEqual(stay, ship.TimeLeft, 0.1f);

            var before = _rig.Session.Time;
            _rig.Run(0.5f);
            Assert.AreEqual(hasLinh ? 0.5f : 0f, _rig.Session.Time - before, 0.05f);
        }

        [Test]
        public void LateCutoff_NoShipIsCalledToADockAfterIt()
        {
            _rig.OpenNormal(TradeRig.Line("CGO-101", 40));
            _rig.Run(272f);
            var called = _rig.Session.Menu[0].Reserved + _rig.Session.Menu[0].Sold;
            var queued = _rig.Session.Queue.Count;

            _rig.Run(10f);

            Assert.That(_rig.Session == null || _rig.Session.Menu[0].Reserved + _rig.Session.Menu[0].Sold <= called,
                $"queued at cutoff: {queued}");
        }

        [Test]
        public void Settlement_UnattendedSession_LosesMaterialKeepsProductsAndClampsReputation()
        {
            _rig.Stock("CGO-116", 2);
            _rig.OpenNormal(TradeRig.Line("CGO-101", 10), TradeRig.Line("CGO-116", 2));

            _rig.RunUntil(() => _rig.Trade.Session == null);

            var report = _rig.Trade.LastReport;
            var made = _rig.Storage.Count("CGO-101");
            var lost = 0;
            foreach (var item in report.Lost)
            {
                lost += item.Quantity;
            }
            Assert.AreEqual(10, made + lost);
            Assert.AreEqual(2, _rig.Storage.Count("CGO-116"));
            Assert.AreEqual(0, _rig.Storage.Tally);
            Assert.AreEqual(0, _rig.Trade.Reputation);
            Assert.Less(report.ReputationChange, 0);
        }

        [Test]
        public void Waste_WhenTrayIsFull_StopsTheFabricatorUntilDisposed()
        {
            _rig.OpenNormal(TradeRig.Line("CGO-101", 30));
            for (var i = 0; i < 10; i++)
            {
                Assert.IsTrue(_rig.RunUntil(() => IsFirstOrderReady), "product " + i);
                _rig.DeliverFirst();
            }
            Assert.AreEqual(100f, _rig.Session.Waste);
            Assert.IsTrue(_rig.RunUntil(() => (_rig.Session.Block & TradeBlock.WasteFull) != 0, 30f));
            _rig.Run(2f);

            _rig.StandAt(_rig.Trade.Layout.Waste);
            _rig.Requests.Send(new DisposeWasteRequest());
            _rig.Run(0.02f);

            Assert.AreEqual(0f, _rig.Session.Waste);
            Assert.IsNotNull(_rig.Session.JobProductKey);
            _rig.RunUntil(() => _rig.Trade.Session == null);
            Assert.IsFalse(_rig.Trade.LastReport.Cause.IsEmpty);
            Assert.IsTrue(_rig.Crew.Flags.Contains(StoryFlags.WasteDisposed));
        }

        [Test]
        public void Heat_RunningWithoutCooling_OverheatsThenResumesAndCoolingSetsTheFlag()
        {
            _rig.OpenNormal(TradeRig.Line("CGO-101", 40));
            Assert.IsTrue(_rig.RunUntil(() =>
            {
                if (IsFirstOrderReady)
                {
                    _rig.DeliverFirst();
                }
                if (_rig.Session.Waste >= 80f)
                {
                    _rig.Session.DisposeWaste();
                }
                return _rig.Session.IsOverheated;
            }));
            _rig.Run(5f);
            Assert.AreNotEqual(0, (int)(_rig.Session.Block & TradeBlock.Overheated) + (_rig.Session.JobProductKey == null ? 1 : 0));

            _rig.StandAt(_rig.Trade.Layout.Cooling);
            var before = _rig.Session.Heat;
            _rig.Requests.Send(new SetTradeWorkRequest { Work = TradeWork.Cooling, IsActive = true });
            _rig.Run(1f);
            _rig.Requests.Send(new SetTradeWorkRequest { Work = TradeWork.Cooling, IsActive = false });

            Assert.Less(_rig.Session.Heat, before - 13f);
            _rig.RunUntil(() => _rig.Trade.Session == null);
            Assert.IsTrue(_rig.Crew.Flags.Contains(StoryFlags.FabricatorCooled));
        }

        [Test]
        public void Stage_AfterDisposingAndCooling_IsTwo()
        {
            _rig.Crew.Milestones.Add(GameIds.MilestoneFirstOrder);
            Assert.AreEqual(TradeStage.Stage1, _rig.Trade.NextStage);
            _rig.Crew.Flags.Add(StoryFlags.WasteDisposed);
            _rig.Crew.Flags.Add(StoryFlags.FabricatorCooled);

            Assert.AreEqual(TradeStage.Stage2, _rig.Trade.NextStage);
        }

        [Test]
        public void Service_AcceptedAndLeftAlone_CostsReputationOnceAfterDelivery()
        {
            _rig.Crew.Flags.Add(StoryFlags.WasteDisposed);
            _rig.Crew.Flags.Add(StoryFlags.FabricatorCooled);
            _rig.OpenNormal(TradeRig.Line("CGO-101", 20));
            _rig.Random.Next = 0d;
            _rig.RunUntil(() => HasOrder);
            var dock = _rig.Session.Orders[0].Dock;
            _rig.StandAt(_rig.Trade.Layout.Dock(dock));
            _rig.Requests.Send(new AcceptServiceRequest { Dock = dock });
            _rig.RunUntil(() => IsFirstOrderReady);
            _rig.DeliverFirst();
            var earned = _rig.Session.Stats.ReputationChange;
            var service = _rig.Session.Docks[dock].Ship.Service;
            Assert.AreEqual(ServiceTiming.AfterDelivery, service.Timing);

            _rig.Run(25.1f);

            Assert.AreEqual(ShipState.Undocking, _rig.Session.Docks[dock].Ship?.State ?? ShipState.Undocking);
            Assert.AreEqual(0, _rig.Session.Stats.ServicesDone);
            Assert.That(_rig.Session.Stats.ReputationChange, Is.LessThanOrEqualTo(earned - 2));
        }

        [Test]
        public void Release_CarrierGone_PutsTheProductBackOnTheCounter()
        {
            _rig.OpenNormal(TradeRig.Line("CGO-101", 20));
            _rig.RunUntil(() => IsFirstOrderReady);
            var guest = new Novent.Core.Session.PlayerId(9);
            Assert.IsTrue(_rig.Session.Take(guest, 0));

            _rig.Run(0.02f);

            Assert.IsNull(_rig.Session.Hand(guest));
            Assert.AreEqual("CGO-101", _rig.Session.Counter[0]);
        }
    }
}
