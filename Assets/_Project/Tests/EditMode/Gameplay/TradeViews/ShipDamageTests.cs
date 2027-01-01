using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.TradeViews;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.TradeViews
{
    public class ShipDamageTests
    {
        [Test]
        public void Of_ShowsTheDamage_ThenTheRepair()
        {
            Assert.That(ShipDamage.Of("TA01", null, "CGO-101", false, false, 0f).Front, Is.EqualTo("TA01-va-hong"));
            Assert.That(ShipDamage.Of("TA01", null, "CGO-101", true, false, 5f).Front, Is.EqualTo("TA01-va-lanh"));
            Assert.That(ShipDamage.Of("TA02", null, "CGO-115", false, false, 0f).Behind, Is.EqualTo("TA02-cap-hong"));
            Assert.That(ShipDamage.Of("TA02", null, "CGO-164", true, false, 1f).Front, Is.Null, "the flash is over");
        }

        [Test]
        public void Of_WearsTheColoursOfTheTrade()
        {
            var look = ShipDamage.Of("TA02", "keo-xac", null, false, false, 0f);

            Assert.That(look.Body, Is.EqualTo("keo-xac"));
            Assert.That(ShipDamage.TryGetCell(look.Body, out _), Is.True);
        }

        [Test]
        public void Pose_LeansOnlyWhileUnrepaired()
        {
            Assert.That(ShipDamage.PoseOf("CGO-116", false, ShipState.Waiting, 0f, false).Tilt, Is.LessThan(0f));
            Assert.That(ShipDamage.PoseOf("CGO-116", true, ShipState.Undocking, 0f, false).Tilt, Is.EqualTo(0f));
        }
    }
}
