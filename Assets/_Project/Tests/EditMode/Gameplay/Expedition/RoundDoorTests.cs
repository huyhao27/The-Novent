using Novent.Gameplay.Shared.Expedition;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Expedition
{
    public sealed class RoundDoorTests
    {
        private const float Step = 0.1f;

        private RoundDoor _door;

        [SetUp]
        public void SetUp()
        {
            _door = new RoundDoor(new DoorNumbers
            {
                OpenRange = 7f, CloseRange = 9f, OpenSeconds = 0.6f, EnterRadius = 1.2f,
                EnterHold = 0.4f, EnterMaxSpeed = 3f, RearmRange = 3f
            });
        }

        [Test]
        public void Leaves_OpenWithinSevenAndCloseBeyondNine()
        {
            Stay(8f, 0f, 1f);
            Assert.That(_door.Open, Is.EqualTo(0f));

            Stay(7f, 0f, 0.6f);
            Assert.That(_door.Open, Is.EqualTo(1f).Within(0.001f));

            Stay(8f, 0f, 1f);
            Assert.That(_door.Open, Is.EqualTo(1f).Within(0.001f));

            Stay(9.5f, 0f, 1f);
            Assert.That(_door.Open, Is.EqualTo(0f));
        }

        [Test]
        public void Takes_WhoStaysSlowlyOverIt_Once()
        {
            Stay(5f, 0f, Step);

            Assert.That(Stay(1f, 1f, 0.3f), Is.EqualTo(0));
            Assert.That(Stay(1f, 1f, 2f), Is.EqualTo(1));
        }

        [Test]
        public void Ignores_WhoFliesOver()
        {
            Stay(5f, 0f, Step);

            Assert.That(Stay(1f, 3.5f, 2f), Is.EqualTo(0));
        }

        [Test]
        public void Ignores_WhoHasNotBeenAway()
        {
            Assert.That(Stay(1f, 0f, 2f), Is.EqualTo(0));
        }

        private int Stay(float far, float speed, float seconds)
        {
            var taken = 0;
            for (var i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
            {
                taken += _door.Step(new Vector2(far, 0f), speed, Step) ? 1 : 0;
            }
            return taken;
        }
    }
}
