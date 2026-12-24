using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Visuals
{
    public sealed class VisualTableTests
    {
        private readonly VisualEntry _default = new();
        private readonly VisualEntry _crack = new();
        private readonly VisualEntry _override = new();
        private VisualTable _table;

        [SetUp]
        public void SetUp()
        {
            _table = new VisualTable();
            _table.AddGenerated("SLV-102", "default", _default);
            _table.AddGenerated("SLV-102", "crack1", _crack);
        }

        [Test]
        public void TryGet_MissingState_FallsBackToDefault()
        {
            Assert.That(_table.TryGet("SLV-102", "crack2", out var entry), Is.True);
            Assert.That(entry, Is.SameAs(_default));
        }

        [Test]
        public void TryGet_UnknownId_ReturnsFalse()
        {
            Assert.That(_table.TryGet("SLV-999", "default", out _), Is.False);
            Assert.That(_table.TryGet(null, "default", out _), Is.False);
        }

        [Test]
        public void TryGet_OverrideForAllStates_WinsOverEveryGeneratedState()
        {
            _table.AddOverride("SLV-102", "", _override);

            _table.TryGet("SLV-102", "crack1", out var entry);

            Assert.That(entry, Is.SameAs(_override));
        }

        [Test]
        public void TryGet_OverrideForOneState_LeavesOthers()
        {
            _table.AddOverride("SLV-102", "crack1", _override);

            _table.TryGet("SLV-102", "crack1", out var cracked);
            _table.TryGet("SLV-102", "default", out var whole);

            Assert.That(cracked, Is.SameAs(_override));
            Assert.That(whole, Is.SameAs(_default));
        }

        [Test]
        public void States_MoodAndVentNames_MatchCatalogStates()
        {
            foreach (CreatureMood mood in System.Enum.GetValues(typeof(CreatureMood)))
            {
                Assert.That(VisualStates.OfMood(mood), Is.EqualTo(mood.ToString()));
            }
            Assert.That(VisualStates.OfVentDirection(Vector2.right), Is.EqualTo("X"));
            Assert.That(VisualStates.OfVentDirection(Vector2.up), Is.EqualTo("Z"));
            Assert.That(VisualStates.OfVentDirection(new Vector2(-1f, -1f)), Is.EqualTo("NXNZ"));
            Assert.That(VisualStates.OfVentDirection(Vector2.down), Is.EqualTo("NZ"));
        }
    }
}
