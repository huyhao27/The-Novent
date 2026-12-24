using System.Collections.Generic;
using Novent.Gameplay.Shared.Trade;
using Novent.Tests.UI.Fakes;
using Novent.UI.Port;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.UI
{
    public class PortReaderTests
    {
        private const string Scrap = "CGO-101";
        private const string Cable = "CGO-102";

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
            Assert.That(PortReader.AdviceOf(_port, null).Key, Is.EqualTo("ui.port.advice.tikko"));

            _port.DockList.Add(new FakeDock { HasShip = true });
            _port.OrderList.Add(new FakeOrder(Scrap));
            Assert.That(PortReader.AdviceOf(_port, null).Key, Is.EqualTo("ui.port.advice.making"));

            _port.CounterList[1] = Scrap;
            Assert.That(PortReader.AdviceOf(_port, null).Key, Is.EqualTo("ui.port.advice.take"));
            Assert.That(PortReader.AdviceOf(_port, Scrap).Key, Is.EqualTo("ui.port.advice.deliver"));
        }

        [Test]
        public void AdviceOf_JammedDockWithShipsWaiting_PointsToIt()
        {
            var ship = new FakeDock { HasShip = true };
            _port.DockList.Add(ship);
            _port.DockList.Add(new FakeDock { Index = 1, NeedsReset = true });
            _port.Waiting.Add(ship);

            var advice = PortReader.AdviceOf(_port, null);

            Assert.That(advice.Key, Is.EqualTo("ui.port.advice.reset"));
            Assert.That(advice.Args[0], Is.EqualTo(2));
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
