using NUnit.Framework;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.TripViews;
using Novent.Tests.Gameplay.Content;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class EffectMathTests
    {
        private const float Tolerance = 1e-3f;

        private readonly Vector2[] _points = new Vector2[OutlineMath.MaxPoints];

        [Test]
        public void Step_LettingGo_DiesDownWithoutJumping()
        {
            var jet = new JetFlame();
            jet.Step(Vector2.right, true, true, false, false, 0.02f);
            var start = jet.Strength;
            for (var i = 0; i < 20; i++)
            {
                jet.Step(Vector2.right, true, false, false, false, 0.02f);
            }

            Assert.That(start, Is.InRange(0.4f, 0.9f));
            Assert.That(jet.Strength, Is.EqualTo(1f));
            Assert.That(jet.Lag.x, Is.EqualTo(-1f).Within(Tolerance));
            jet.Step(Vector2.right, false, false, false, false, 0.1f);
            Assert.That(jet.Strength, Is.EqualTo(0.5f).Within(Tolerance));
            jet.Step(Vector2.right, false, false, false, false, 0.2f);
            Assert.That(jet.Strength, Is.EqualTo(0f));
        }

        [TestCase(0.5f, null)]
        [TestCase(0.25f, OxygenBreath.Critical)]
        [TestCase(0.1f, OxygenBreath.Emergency)]
        [TestCase(0f, null)]
        public void LevelOf_Oxygen_StartsAtAQuarter(float share, string expected)
        {
            Assert.That(OxygenBreath.LevelOf(share), Is.EqualTo(expected));
        }

        [Test]
        public void GapAt_LessOxygen_BreathesFaster()
        {
            Assert.That(OxygenBreath.GapAt(0.25f), Is.EqualTo(1.8f).Within(Tolerance));
            Assert.That(OxygenBreath.GapAt(0.05f), Is.EqualTo(0.9f).Within(Tolerance));
        }

        [Test]
        public void Left_ClosingCore_BeatsFasterWithoutAJump()
        {
            Assert.That(BossBeat.Left(2.001f), Is.EqualTo(BossBeat.Left(1.999f)).Within(0.01f));
            Assert.That(BossBeat.Left(5f) - BossBeat.Left(4f), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(BossBeat.Left(1f) - BossBeat.Left(0f), Is.EqualTo(2.5f).Within(Tolerance));
        }

        [Test]
        public void WoundOf_RealLimits_GetsWorse()
        {
            var content = new ContentDatabase(ProjectContent.Read("Tables", "*.csv"));
            content.Creatures.TryGet("DL-G02", out var creature);
            var slow = creature.Slow;

            Assert.That(CreatureEffectsView.WoundOf(100f, 100f, slow), Is.EqualTo(0));
            Assert.That(CreatureEffectsView.WoundOf(slow.HpMidRatio * 100f - 1f, 100f, slow), Is.EqualTo(1));
            Assert.That(CreatureEffectsView.WoundOf(slow.HpLowRatio * 100f - 1f, 100f, slow), Is.EqualTo(2));
        }

        [Test]
        public void Warning_CircleAttack_ClosesInOnTheBody()
        {
            Assert.That(ReachOfWarning(Attack("Area", 0f)), Is.EqualTo(4f).Within(Tolerance));
            Assert.That(ReachOfWarning(Attack("Area", 1f)), Is.EqualTo(0.5f).Within(Tolerance));
        }

        [TestCase("Dash", 6f)]
        [TestCase("Cone", 4f)]
        public void Warning_OtherAttacks_RunOutToTheirReach(string type, float reach)
        {
            Assert.That(ReachOfWarning(Attack(type, 1f)), Is.EqualTo(reach).Within(Tolerance));
        }

        [TestCase(2f, 0.4f, 0f)]
        [TestCase(0.4f, 2f, 0f)]
        [TestCase(2f, 0.4f, 30f)]
        public void Leaf_BothSides_MeetInTheMiddle(float width, float depth, float degrees)
        {
            var door = MapSolid.Box("D1", "CinderDoor", new Vector2(3f, 4f), new Vector2(width, depth), degrees, 1.5f);

            var left = DoorLeaves.Leaf(door, -1);
            var right = DoorLeaves.Leaf(door, 1);

            Assert.That(Vector2.Distance((left.Center + right.Center) / 2f, door.Center), Is.LessThan(Tolerance));
            Assert.That((left.Center - right.Center).magnitude, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(left.Size.x * left.Size.y * 2f, Is.EqualTo(width * depth).Within(Tolerance));
        }

        [Test]
        public void Warning_OfAStab_RunsAlongItsStrip()
        {
            var stab = Attack("Line", 1f);

            Assert.That(AttackShapes.ResultOf(stab), Is.EqualTo(AttackShapes.Line));
            Assert.That(AttackShapes.ReachOf(stab), Is.EqualTo(6f));
            Assert.That(AttackShapes.Warning(_points, stab, 0.5f), Is.EqualTo(3));
            Assert.That(Vector2.Distance(_points[1], new Vector2(6f, 0f)), Is.LessThan(Tolerance));
        }

        private static AttackView Attack(string type, float progress)
        {
            return new AttackView(type, Vector2.zero, Vector2.right, 6f, 1f, 4f, 60f, progress, false);
        }

        private float ReachOfWarning(in AttackView attack)
        {
            var count = AttackShapes.Warning(_points, attack, 0.5f);
            var reach = 0f;
            for (var i = 0; i < count; i++)
            {
                reach = Mathf.Max(reach, Mathf.Abs(_points[i].magnitude));
            }

            return reach;
        }
    }
}
