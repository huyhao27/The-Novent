using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Trade
{
    public sealed class PortControlsTests
    {
        private TradeRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new TradeRig();
            _rig.Stock("RES-101", 200);
            _rig.Crew.Flags.Add(StoryFlags.WasteDisposed);
            _rig.Crew.Flags.Add(StoryFlags.FabricatorCooled);
            _rig.OpenNormal(TradeRig.Line("CGO-101", 20));
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        private void Press(bool isDown, float seconds)
        {
            for (var i = 0; i < System.Math.Round(seconds / TradeRig.Step); i++)
            {
                _rig.Interactions.Step(isDown, TradeRig.Step);
                _rig.Trade.Step(TradeRig.Step);
            }
        }

        [Test]
        public void Open_PutsTheWalkerInThePort_AndCloseTakesItOut()
        {
            Assert.IsTrue(_rig.Walker.IsActive);
            Assert.AreEqual(13f, _rig.Walker.Room.Bounds.width);
            Assert.AreEqual(5, _rig.Walker.Room.Solids.Count);
            Assert.IsTrue(_rig.Interactions.HasProvider);

            _rig.RunUntil(() => _rig.Trade.Session == null);

            Assert.IsFalse(_rig.Walker.IsActive);
            Assert.IsFalse(_rig.Interactions.HasProvider);
        }

        [Test]
        public void Press_AtCounterWithProduct_TakesIt()
        {
            _rig.RunUntil(() => _rig.Session.Counter[0] != null);
            _rig.StandAt(_rig.Trade.Layout.Counter(0));

            Press(true, 0.02f);

            Assert.AreEqual("CGO-101", _rig.Session.Hand(_rig.Walker.Owner));
        }

        [Test]
        public void HoldService_ReleasedHalfway_KeepsProgress_AndFinishingPaysOnce()
        {
            _rig.Random.Next = 0d;
            _rig.RunUntil(() => _rig.Session.Orders.Count > 0);
            var dock = _rig.Session.Orders[0].Dock;
            _rig.StandAt(_rig.Trade.Layout.Dock(dock));
            Press(true, 0.02f);
            Press(false, 0.02f);

            Press(true, 3f);
            Press(false, 0.1f);
            var half = _rig.Session.Docks[dock].Ship.Service.Progress;
            Press(true, 3.5f);

            Assert.AreEqual(0.5f, half, 0.02f);
            Assert.AreEqual(1, _rig.Session.Stats.ServicesDone);
            Assert.AreEqual(20, _rig.Session.Stats.ServicePay);
        }

        [Test]
        public void Decline_AtDockWithOffer_TurnsItDownForFree()
        {
            _rig.Random.Next = 0d;
            _rig.RunUntil(() => _rig.Session.Orders.Count > 0);
            var dock = _rig.Session.Orders[0].Dock;
            _rig.StandAt(_rig.Trade.Layout.Dock(dock));
            _rig.Commands.Command.DeclinePressed = true;

            _rig.Run(0.02f);

            Assert.AreEqual(ServiceState.Declined, _rig.Session.Docks[dock].Ship.Service.State);
            Assert.AreEqual(0, _rig.Session.Stats.ReputationChange);
        }
    }
}
