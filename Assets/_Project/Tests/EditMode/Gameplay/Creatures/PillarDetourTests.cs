using Novent.Gameplay.Creatures;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    public sealed class PillarDetourTests
    {
        [Test]
        public void Direction_NothingBetween_IsStraight()
        {
            var direction = PillarDetour.Direction(Vector2.zero, new Vector2(10f, 0f), new Vector2(5f, 6f), 2f);

            Assert.That(direction, Is.EqualTo(Vector2.right));
        }

        [TestCase(0.5f)]
        [TestCase(-0.5f)]
        public void Direction_PillarBetween_PassesAlongTheNearerSide(float pillarOffset)
        {
            var pillar = new Vector2(5f, pillarOffset);
            var direction = PillarDetour.Direction(Vector2.zero, new Vector2(10f, 0f), pillar, 2f);

            // A tangent: the closest it gets to the pillar is the radius asked for, on the open side.
            var aside = pillar.x * direction.y - pillar.y * direction.x;
            Assert.That(Mathf.Abs(aside), Is.EqualTo(2f).Within(1e-4f));
            Assert.That(Mathf.Sign(direction.y), Is.EqualTo(-Mathf.Sign(pillarOffset)));
        }

        [Test]
        public void Direction_Chase_ReachesTheOtherSide()
        {
            var position = Vector2.zero;
            var target = new Vector2(10f, 0f);
            var pillar = new Vector2(5f, 0f);
            for (var i = 0; i < 400 && Vector2.Distance(position, target) > 0.2f; i++)
            {
                position += PillarDetour.Direction(position, target, pillar, 2f) * 0.05f;
                Assert.That(Vector2.Distance(position, pillar), Is.GreaterThan(1.95f));
            }
            Assert.That(Vector2.Distance(position, target), Is.LessThan(0.21f));
        }
    }
}
