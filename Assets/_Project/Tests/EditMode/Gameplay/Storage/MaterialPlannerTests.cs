using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Storage
{
    public class MaterialPlannerTests
    {
        private ChapterRig _rig;

        [SetUp]
        public void SetUp() => _rig = new ChapterRig();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        private static string Text(IReadOnlyList<ItemAmount> items)
        {
            var parts = new List<string>();
            foreach (var item in items)
            {
                parts.Add($"{item.ItemId}x{item.Quantity}");
            }
            return string.Join(" ", parts);
        }

        [Test]
        public void Plan_MissingComponent_IsRefinedFromRaw()
        {
            _rig.Give(new ItemAmount("COM-101", 1), new ItemAmount("RES-101", 9));

            var plan = _rig.Planner.Plan(new[] { new ItemAmount("COM-101", 3) }, 1, true);

            Assert.That(plan.IsAffordable, Is.True);
            Assert.That(Text(plan.Taken), Is.EqualTo("COM-101x1 RES-101x6"));
            Assert.That(Text(plan.Refined), Is.EqualTo("COM-101x2"));
        }

        [Test]
        public void Plan_ComponentOfAComponent_IsRefinedToo()
        {
            // A bottle needs water and a steel plate, both refined.
            _rig.Give(new ItemAmount("RES-101", 3), new ItemAmount("RES-105", 2));

            var plan = _rig.Planner.Plan(new[] { new ItemAmount("CON-101", 1) }, 1, true);

            Assert.That(plan.IsAffordable, Is.True);
            Assert.That(Text(plan.Refined), Is.EqualTo("COM-105x1 COM-101x1 CON-101x1"));
        }

        [Test]
        public void Plan_RawNotEnough_ListsRawAsMissing()
        {
            _rig.Give(new ItemAmount("RES-101", 2));

            var plan = _rig.Planner.Plan(new[] { new ItemAmount("COM-101", 1) }, 1, true);

            Assert.That(Text(plan.Missing), Is.EqualTo("RES-101x1"));
        }

        [Test]
        public void Plan_RefiningNotAllowed_ListsComponentAsMissing()
        {
            _rig.Give(new ItemAmount("RES-101", 9));

            var plan = _rig.Planner.Plan(new[] { new ItemAmount("COM-101", 1) }, 2, false);

            Assert.That(Text(plan.Missing), Is.EqualTo("COM-101x2"));
        }

        [Test]
        public void Plan_TwoInputsFromTheSameRaw_DoNotShareIt()
        {
            _rig.Give(new ItemAmount("RES-102", 3));

            var plan = _rig.Planner.Plan(new[] { new ItemAmount("COM-102", 1), new ItemAmount("RES-102", 1) }, 1, true);

            Assert.That(Text(plan.Missing), Is.EqualTo("RES-102x1"));
        }
    }
}
