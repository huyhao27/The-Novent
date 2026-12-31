using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Trade;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Trade
{
    /// <summary>The three small games a ship can ask for, through the rules and through the local controls.</summary>
    public sealed class ServiceGamesTests
    {
        private readonly List<TradeServiceMistakeEvent> _mistakes = new();
        private readonly List<TradeServiceStepEvent> _steps = new();
        private readonly List<TradeServiceDoneEvent> _done = new();
        private TradeRig _rig;

        private int Dock => _rig.Session.Orders[0].Dock;

        private ShipService Service => (ShipService)_rig.Session.Docks[Dock].Ship.Service;

        [SetUp]
        public void SetUp()
        {
            _mistakes.Clear();
            _steps.Clear();
            _done.Clear();
            _rig = new TradeRig();
            EventBus<TradeServiceMistakeEvent>.Subscribe(_mistakes.Add);
            EventBus<TradeServiceStepEvent>.Subscribe(_steps.Add);
            EventBus<TradeServiceDoneEvent>.Subscribe(_done.Add);
            _rig.Stock("RES-101", 200);
            _rig.Crew.Flags.Add(StoryFlags.WasteDisposed);
            _rig.Crew.Flags.Add(StoryFlags.FabricatorCooled);
            _rig.OpenNormal(TradeRig.Line("CGO-101", 20));
            _rig.Random.Next = 0d;
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        // The kinds before it count as met, so the first ship asks for this one.
        private void WaitFor(ServiceKind kind, bool isAccepted = true)
        {
            var history = _rig.Session.State.History;
            for (var i = 0; i < (int)kind; i++)
            {
                history.MarkSeen((ServiceKind)i);
            }
            Assert.IsTrue(_rig.RunUntil(() => _rig.Session.Orders.Count > 0 && Service != null));
            Assert.AreEqual(kind, Service.Kind);
            _rig.StandAt(_rig.Trade.Layout.Dock(Dock));
            if (isAccepted)
            {
                _rig.Requests.Send(new AcceptServiceRequest { Dock = Dock });
            }
        }

        private void Press(bool isDown, float seconds)
        {
            for (var i = 0; i < System.Math.Round(seconds / TradeRig.Step); i++)
            {
                _rig.Interactions.Step(isDown, TradeRig.Step);
                _rig.Trade.Step(TradeRig.Step);
            }
        }

        private void Digit(int digit)
        {
            _rig.Commands.Command.Digit = digit;
            _rig.Trade.Step(TradeRig.Step);
            _rig.Commands.Command.Digit = 0;
        }

        [Test]
        public void Offer_EveryKindOnceInOrder_ThenByChance()
        {
            var state = _rig.Session.State;
            var maker = new ServiceMaker(state);
            _rig.ServiceRandom.Next = 0d;

            var kinds = new List<ServiceKind>();
            for (var i = 0; i < 4; i++)
            {
                kinds.Add(maker.Make(0, ServiceTiming.BeforeDelivery, "CGO-101").Kind);
            }

            CollectionAssert.AreEqual(
                new[] { ServiceKind.Recharge, ServiceKind.Hull, ServiceKind.Diagnosis, ServiceKind.Recharge }, kinds);
        }

        [TestCase("CGO-101", ServiceKind.Hull)]
        [TestCase("CGO-115", ServiceKind.Hull)]
        [TestCase("CGO-116", ServiceKind.Recharge)]
        [TestCase("CGO-161", ServiceKind.Diagnosis)]
        [TestCase("CGO-162", ServiceKind.Hull)]
        [TestCase("CGO-163", null)]
        [TestCase("CGO-164", ServiceKind.Recharge)]
        public void Offer_AfterSale_FollowsTheProductOnceEveryKindIsMet(string productId, ServiceKind? expected)
        {
            var maker = new ServiceMaker(_rig.Session.State);
            _rig.ServiceRandom.Next = 0d;
            for (var i = 0; i < 3; i++)
            {
                maker.Make(0, ServiceTiming.BeforeDelivery, "CGO-101");
            }

            Assert.AreEqual(expected, maker.Make(0, ServiceTiming.AfterDelivery, productId)?.Kind);
        }

        [TestCase(0.635, true)]
        [TestCase(0.815, true)]
        [TestCase(0.634, false)]
        [TestCase(0.816, false)]
        public void Recharge_LetGoAtTheZoneEdges_CountsTheEdgesIn(double charge, bool isServed)
        {
            WaitFor(ServiceKind.Recharge);
            var service = Service;
            Assert.AreEqual(0.635d, service.ZoneFrom, 1e-9);
            Assert.AreEqual(0.815d, service.ZoneTo, 1e-9);
            service.ZoneFrom = 0.635d;
            service.ZoneTo = 0.815d;
            var player = _rig.Walker.Owner;
            _rig.Session.SetWork(player, TradeWork.Service, Dock, true);
            service.Charge = charge;

            _rig.Session.SetWork(player, TradeWork.Service, Dock, false);

            Assert.AreEqual(isServed ? ServiceState.Done : ServiceState.Accepted, service.State);
            Assert.AreEqual(isServed ? 0 : 1, _mistakes.Count);
            Assert.AreEqual(isServed ? 20 : 0, _rig.Session.Stats.ServicePay);
        }

        [Test]
        public void Recharge_HeldAndReleasedByKey_PaysOnce()
        {
            WaitFor(ServiceKind.Recharge);

            Press(true, 1.8f);
            Assert.AreEqual(0.72f, Service.Progress, 0.02f);
            Press(false, 0.04f);

            Assert.AreEqual(1, _done.Count);
            Assert.AreEqual(ServiceState.Done, Service.State);
            Assert.AreEqual(1, _rig.Session.Stats.ServicesDone);
        }

        [Test]
        public void Recharge_ReleasedTooEarly_StartsOverAfterAPauseWithANewZone()
        {
            WaitFor(ServiceKind.Recharge);
            var left = Service.Left;
            Press(true, 0.5f);
            _rig.ServiceRandom.Next = 1d;

            Press(false, 0.02f);
            Assert.AreEqual(0f, Service.Progress);
            Assert.IsTrue(Service.IsPaused);
            Assert.AreEqual(0.94d, Service.ZoneTo, 1e-9);
            Press(true, 0.4f);
            Assert.AreEqual(0f, Service.Progress);

            Press(true, 0.6f);

            Assert.IsFalse(Service.IsPaused);
            Assert.Greater(Service.Progress, 0.1f);
            Assert.AreEqual(1, _mistakes.Count);
            Assert.AreEqual(0, _rig.Session.Stats.ReputationChange);
            Assert.AreEqual(left, Service.Left);
        }

        [Test]
        public void Recharge_WalkingOff_LosesTheChargeWithoutAMistake()
        {
            WaitFor(ServiceKind.Recharge);
            Press(true, 0.5f);
            Assert.Greater(Service.Progress, 0f);

            _rig.StandAt(Vector2.zero);
            Press(true, 0.04f);

            Assert.AreEqual(0f, Service.Progress);
            Assert.IsEmpty(_mistakes);
            Assert.IsFalse(Service.IsPaused);
        }

        [Test]
        public void Hull_AtTheDockItself_OffersNothing()
        {
            WaitFor(ServiceKind.Hull);

            Assert.IsNull(_rig.Session.ActionAt(_rig.Walker.Owner, new PortSpot(PortSpotKind.Dock, Dock, default)));
        }

        [TestCase(0d, 2)]
        [TestCase(0.5d, 3)]
        [TestCase(0.99d, 4)]
        public void Hull_EveryLeakSealed_IsServedAtTheLastOne(double random, int leaks)
        {
            _rig.ServiceRandom.Next = random;
            WaitFor(ServiceKind.Hull);
            var service = Service;
            Assert.AreEqual(leaks, service.Leaks.Length);

            foreach (var leak in service.Leaks)
            {
                Assert.AreEqual(ServiceState.Accepted, service.State);
                _rig.StandAt(leak.Stand);
                Press(true, 1.24f);
                Press(false, 0.04f);
                Assert.IsTrue(leak.IsSealed);
            }

            Assert.AreEqual(ServiceState.Done, service.State);
            Assert.AreEqual(leaks, _steps.Count);
            Assert.AreEqual(1, _done.Count);
        }

        [Test]
        public void Hull_ReleasedEarly_LeavesTheLeakOpen()
        {
            WaitFor(ServiceKind.Hull);
            _rig.StandAt(Service.Leaks[0].Stand);

            Press(true, 1f);
            Press(false, 0.04f);
            Press(true, 1f);

            Assert.IsFalse(Service.Leaks[0].IsSealed);
            Assert.IsEmpty(_mistakes);
        }

        [Test]
        public void Hull_SealFromOutOfReach_IsIgnored()
        {
            WaitFor(ServiceKind.Hull);
            _rig.StandAt(Vector2.zero);

            _rig.Requests.Send(new SealLeakRequest { Dock = Dock, Leak = 0 });

            Assert.IsFalse(Service.Leaks[0].IsSealed);
        }

        [Test]
        public void Diagnosis_WrongModule_PausesThenTheRightOnePays()
        {
            WaitFor(ServiceKind.Diagnosis);
            var service = Service;
            Assert.AreEqual(4, service.FaultyModule);

            Assert.IsTrue(_rig.Session.PickModule(Dock, 1));
            Assert.AreEqual(1, service.WrongModule);
            Assert.IsFalse(_rig.Session.PickModule(Dock, 4));
            _rig.Run(0.54f);
            Assert.IsFalse(service.IsPaused);
            Assert.IsTrue(_rig.Session.PickModule(Dock, 4));

            Assert.AreEqual(ServiceState.Done, service.State);
            Assert.AreEqual(1, _mistakes.Count);
            Assert.AreEqual(1, _done.Count);
        }

        [TestCase(0)]
        [TestCase(7)]
        public void Diagnosis_NoSuchModule_DoesNotCount(int module)
        {
            WaitFor(ServiceKind.Diagnosis);

            Assert.IsFalse(_rig.Session.PickModule(Dock, module));
            Assert.IsEmpty(_mistakes);
        }

        [Test]
        public void Board_AcceptingADiagnosis_OpensItAndDigitsPick()
        {
            WaitFor(ServiceKind.Diagnosis, false);
            var board = (PortControls)_rig.Trade.Presence;

            Press(true, 0.02f);
            Assert.AreEqual(Dock, board.Dock);
            Press(false, 0.02f);
            Digit(1);
            Assert.IsTrue(board.IsOpen);
            Assert.AreEqual(1, _mistakes.Count);
            _rig.Run(0.54f);
            Digit(4);
            _rig.Run(0.02f);

            Assert.AreEqual(1, _done.Count);
            Assert.IsFalse(board.IsOpen);
        }

        [Test]
        public void Board_WalkingOff_ClosesItAndDigitsDoNothing()
        {
            WaitFor(ServiceKind.Diagnosis);
            var board = (PortControls)_rig.Trade.Presence;
            Press(true, 0.02f);
            Assert.IsTrue(board.IsOpen);

            _rig.StandAt(Vector2.zero);
            _rig.Run(0.02f);
            Digit(4);

            Assert.IsFalse(board.IsOpen);
            Assert.IsEmpty(_done);
        }

        [Test]
        public void IsNew_UntilTheKindIsFinishedOnce()
        {
            WaitFor(ServiceKind.Diagnosis);
            var service = Service;
            Assert.IsTrue(service.IsNew);

            _rig.Session.PickModule(Dock, service.FaultyModule);

            Assert.IsFalse(service.IsNew);
        }
    }
}
