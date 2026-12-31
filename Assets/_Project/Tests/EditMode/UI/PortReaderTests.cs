using System.Collections.Generic;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Trade;
using Novent.Tests.UI.Fakes;
using Novent.UI.Port;
using Novent.UI.Screens;
using Novent.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.UI
{
    public class PortReaderTests
    {
        private const string Scrap = "CGO-101";
        private const string Cable = "CGO-115";

        private FakePort _port;

        [SetUp]
        public void SetUp()
        {
            _port = new FakePort();
        }

        [TestCase(10f, 10f, PatienceLevel.Enough)]
        [TestCase(5f, 10f, PatienceLevel.Low)]
        [TestCase(2.5f, 10f, PatienceLevel.Danger)]
        [TestCase(1f, 0f, PatienceLevel.Danger)]
        public void LevelOf_Ratio_GivesTheColourStep(float left, float max, PatienceLevel expected)
        {
            Assert.That(PortReader.LevelOf(left, max), Is.EqualTo(expected));
        }

        [TestCase(0f, 0f)]
        [TestCase(0.01f, 0.0625f)]
        [TestCase(0.51f, 0.5625f)]
        [TestCase(1.1f, 1f)]
        public void SegmentedPatience_RoundsUpToAVisibleStep(float ratio, float expected)
        {
            Assert.That(PortReader.SegmentedPatience(ratio), Is.EqualTo(expected));
        }

        [TestCase(ShipState.Docking, true, false)]
        [TestCase(ShipState.Waiting, false, false)]
        [TestCase(ShipState.Waiting, true, true)]
        [TestCase(ShipState.Undocking, true, false)]
        public void HasDockCard_NeedsAMooredShipWithAnOrder(ShipState state, bool hasOrder, bool expected)
        {
            var ship = new Ship(1, "TA02") { State = state, Order = hasOrder ? new Order(1, 0, null, 20d) : null };
            Assert.That(PortReader.HasDockCard(ship), Is.EqualTo(expected));
        }

        [TestCase(TradeStage.Tutorial, ShipState.Docking, 0d, TraderBubble.Visit)]
        [TestCase(TradeStage.Tutorial, ShipState.Served, 5d, TraderBubble.Pay)]
        [TestCase(TradeStage.Tutorial, ShipState.Served, 3d, TraderBubble.Drawing)]
        [TestCase(TradeStage.Temporary, ShipState.Served, 1d, TraderBubble.Pay)]
        [TestCase(TradeStage.Tutorial, ShipState.Undocking, 1d, TraderBubble.Goodbye)]
        public void Bubble_FollowsTheShip(TradeStage stage, ShipState state, double left, TraderBubble expected)
        {
            Assert.That(TraderBubbles.Of(stage, new Ship(1, "TA01") { State = state, Timer = left }, 3f), Is.EqualTo(expected));
        }

        [TestCase(0.25f, TraderBubble.Wait)]
        [TestCase(0.26f, TraderBubble.Ask)]
        public void Bubble_WaitingShip_LooksAtItsPatience(float patience, TraderBubble expected)
        {
            var ship = new Ship(1, "TA01") { State = ShipState.Waiting, Order = new Order(1, 0, null, 20d) { Left = 20d * patience } };
            Assert.That(TraderBubbles.Of(TradeStage.Tutorial, ship, 3f), Is.EqualTo(expected));
        }

        [TestCase(1, "1/1", null)]
        [TestCase(0, "0/1", "Hết suất")]
        public void RowFor_ShowsIconAndRemainingOfLimit(int remaining, string value, string subtitle)
        {
            var row = PortMenuPart.RowFor(new FakeOrder(Scrap, remaining: remaining), new UiText(ShippedContent.Text()));
            Assert.That(row.IconId, Is.EqualTo(Scrap));
            Assert.That(row.Value, Is.EqualTo(value));
            Assert.That(row.Subtitle, Is.EqualTo(subtitle));
        }

        [TestCase("Tally 35", "<sprite name=\"TALLY\"> 35")]
        [TestCase("+35 Tally", "+35 <sprite name=\"TALLY\">")]
        [TestCase("Cần 20 Tally", "Cần 20 <sprite name=\"TALLY\">")]
        [TestCase("Kiếm Tally để mua Van tiết lưu", "Kiếm Tally để mua Van tiết lưu")]
        [TestCase("Chưa đủ Tally", "Chưa đủ <sprite name=\"TALLY\">")]
        [TestCase("Tally 35", "<sprite name=\"TALLY\"> 35")]
        public void FormatTally_PreservesTheAmountAndFallsBackToText(string amount, string withCoin)
        {
            Assert.That(ThemedText.FormatTally(amount, true), Is.EqualTo(withCoin));
            Assert.That(ThemedText.FormatTally(amount, false), Is.EqualTo(amount));
        }

        [TestCase(300f, 0f, 300)]
        [TestCase(300f, 299.75f, 1)]
        [TestCase(300f, 301f, 0)]
        public void SecondsLeft_RoundsUpAndStopsAtZero(float duration, float time, int expected)
        {
            Assert.That(PortClockPart.SecondsLeft(duration, time), Is.EqualTo(expected));
        }

        [Test]
        public void StateOf_SeveralProblems_ShowsTheWorst()
        {
            _port.Block = TradeBlock.CounterFull | TradeBlock.WasteFull;
            Assert.That(PortReader.StateOf(_port), Is.EqualTo(MachineState.WasteFull));

            _port.Block |= TradeBlock.Overheated;
            Assert.That(PortReader.StateOf(_port), Is.EqualTo(MachineState.Overheated));
        }

        [Test]
        public void StateOf_HotOnlyMattersWithMaintenance()
        {
            _port.Heat = 80f;
            _port.JobProductKey = Scrap;
            Assert.That(PortReader.StateOf(_port), Is.EqualTo(MachineState.Working));

            _port.HasMaintenance = true;
            Assert.That(PortReader.StateOf(_port), Is.EqualTo(MachineState.Hot));
        }

        [TestCase(null, TradeBlock.None, false, false)]
        [TestCase(Scrap, TradeBlock.None, true, false)]
        [TestCase(Scrap, TradeBlock.CounterFull, true, true)]
        [TestCase(Scrap, TradeBlock.WasteFull, true, true)]
        [TestCase(Scrap, TradeBlock.Overheated, true, true)]
        [TestCase(null, TradeBlock.CounterFull, false, true)]
        public void FabricatorDial_JobAndBlock_AreIndependent(string product, TradeBlock block, bool hasJob, bool isBlocked)
        {
            _port.JobProductKey = product;
            _port.Block = block;

            Assert.That(PortReader.FabricatorDial(_port), Is.EqualTo((hasJob, isBlocked)));
        }

        [Test]
        public void CollectQueue_FinishedGoodsAndMissingMaterial_AreNotQueued()
        {
            _port.OrderList.Add(new FakeOrder(Scrap));
            _port.OrderList.Add(new FakeOrder(Scrap));
            _port.OrderList.Add(new FakeOrder(Cable));
            _port.CounterList[0] = Scrap;
            _port.LoadedStock[Scrap] = 3;
            var queue = new List<string>();

            PortReader.CollectQueue(_port, new string[] { null }, queue);

            Assert.That(queue, Is.EqualTo(new[] { Scrap }));
        }

        [Test]
        public void CollectMenu_TooManyLines_SoldOutGoLastAndTheRestIsCounted()
        {
            _port.MenuList.Add(new FakeOrder("a", remaining: 0));
            _port.MenuList.Add(new FakeOrder("b"));
            _port.MenuList.Add(new FakeOrder("c"));
            _port.MenuList.Add(new FakeOrder("d"));
            var rows = new List<ITradeMenuItem>();

            var hidden = PortReader.CollectMenu(_port, 3, rows);

            Assert.That(hidden, Is.EqualTo(2));
            Assert.That(rows.ConvertAll(row => row.ProductKey), Is.EqualTo(new[] { "b", "c" }));
        }

        [Test]
        public void AdviceOf_TutorialOrder_LeadsFromMachineToDock()
        {
            _port.Stage = TradeStage.Tutorial;
            Assert.That(PortReader.AdviceOf(_port, null, _port, Vector2.zero).Key, Is.EqualTo("ui.port.advice.tikko"));

            _port.DockList.Add(new FakeDock { HasShip = true });
            _port.OrderList.Add(new FakeOrder(Scrap));
            Assert.That(PortReader.AdviceOf(_port, null, _port, Vector2.zero).Key, Is.EqualTo("ui.port.advice.making"));

            _port.CounterList[1] = Scrap;
            Assert.That(PortReader.AdviceOf(_port, null, _port, Vector2.zero).Key, Is.EqualTo("ui.port.advice.take"));
            Assert.That(PortReader.AdviceOf(_port, Scrap, _port, Vector2.zero).Key, Is.EqualTo("ui.port.advice.deliver"));
        }

        [Test]
        public void AdviceOf_JammedDockWithShipsWaiting_PointsToIt()
        {
            var ship = new FakeDock { HasShip = true };
            _port.DockList.Add(ship);
            _port.DockList.Add(new FakeDock { Index = 1, NeedsReset = true });
            _port.Waiting.Add(ship);

            var advice = PortReader.AdviceOf(_port, null, _port, Vector2.zero);

            Assert.That(advice.Key, Is.EqualTo("ui.port.advice.reset"));
            Assert.That(advice.Args[0], Is.EqualTo(2));
        }

        [Test]
        public void AdviceOf_NewService_ComesBeforeTheMachineUntilTheKindIsKnown()
        {
            _port.Block = TradeBlock.Overheated;
            var service = new FakeService { Kind = ServiceKind.Hull, State = ServiceState.Offered, IsNew = true };
            _port.DockList.Add(new FakeDock { HasShip = true });
            _port.DockList.Add(new FakeDock { Index = 1, HasShip = true, Service = service });
            Assert.That(PortReader.AdviceOf(_port, null, _port, Vector2.zero).Key, Is.EqualTo("ui.port.advice.overheated"));
            Assert.That(PortReader.AdviceOf(_port, null, _port, _port.Dock(1)).Key, Is.EqualTo("ui.port.advice.hull"));

            service.State = ServiceState.Accepted;
            Assert.That(PortReader.AdviceOf(_port, null, _port, Vector2.zero).Key, Is.EqualTo("ui.port.advice.hull"));

            service.IsNew = false;
            Assert.That(PortReader.AdviceOf(_port, null, _port, Vector2.zero).Key, Is.EqualTo("ui.port.advice.overheated"));
        }

        [Test]
        public void AdviceOf_TwoNewServices_IsAboutTheNearest()
        {
            _port.DockList.Add(new FakeDock
            {
                HasShip = true, Service = new FakeService { Kind = ServiceKind.Recharge, State = ServiceState.Accepted, IsNew = true }
            });
            _port.DockList.Add(new FakeDock
            {
                Index = 1, HasShip = true,
                Service = new FakeService { Kind = ServiceKind.Diagnosis, State = ServiceState.Accepted, IsNew = true }
            });

            Assert.That(PortReader.AdviceOf(_port, null, _port, _port.Dock(1)).Key, Is.EqualTo("ui.port.advice.diagnosis"));
            Assert.That(PortReader.AdviceOf(_port, null, _port, _port.Dock(0)).Key, Is.EqualTo("ui.port.advice.recharge"));
        }

        [Test]
        public void Signal_OfTheFaultyModule_IsFlatInTheMiddleOnly()
        {
            Assert.That(SignalPattern.HeightAt(2, 60f, true), Is.Zero);
            Assert.That(SignalPattern.HeightAt(2, 60f, false), Is.Not.Zero);
            Assert.That(SignalPattern.HeightAt(2, 40f, true), Is.EqualTo(SignalPattern.HeightAt(2, 40f, false)));
        }

        [Test]
        public void Signal_SoundModules_BlinkEveryOtherBeat_TheFaultyOneDoesNot()
        {
            for (var beat = 0; beat < 12; beat++)
            {
                var time = beat * 0.5f + 0.1f;
                Assert.That(SignalPattern.IsLit(1, time, false, false), Is.EqualTo(beat % 2 == 1));
                Assert.That(SignalPattern.IsLit(1, time, true, true));
            }
            Assert.That(SignalPattern.IsLit(0, 0.6f, true, false), Is.False);
            Assert.That(SignalPattern.IsLit(0, 1.1f, true, false), Is.False);
        }

        [Test]
        public void WrongOrder_OnlyBesideTheDockAndWithSomethingElseInHand()
        {
            var order = new FakeOrder(Scrap, 1);
            _port.OrderList.Add(order);
            var atDock = new Vector2(10f, 1f);

            Assert.That(PortReader.WrongOrder(_port, _port, atDock, Cable), Is.SameAs(order));
            Assert.That(PortReader.WrongOrder(_port, _port, atDock, Scrap), Is.Null);
            Assert.That(PortReader.WrongOrder(_port, _port, atDock, null), Is.Null);
            Assert.That(PortReader.WrongOrder(_port, _port, Vector2.zero, Cable), Is.Null);
        }
    }
}
