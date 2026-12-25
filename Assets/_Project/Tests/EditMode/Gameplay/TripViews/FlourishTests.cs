using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.TripViews;
using Novent.Tests.Gameplay.Content;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class FlourishTests
    {
        private const float Tolerance = 1e-3f;

        private readonly FlourishSettings _settings = new();

        [Test]
        public void Swim_UnknownSpecies_StaysAsPainted()
        {
            var posture = Posture.Rest;

            CreatureFlourish.Swim(ref posture, CreatureFlourish.StyleOf(_settings.Swimmers, "DL-X"), 0.4f, 0.12f);

            Assert.That(posture.Stretch, Is.EqualTo(Vector2.one));
            Assert.That(posture.Tilt, Is.EqualTo(0f));
        }

        [Test]
        public void Swim_Moth_NarrowsByItsWingSquash()
        {
            var content = new ContentDatabase(ProjectContent.Read("Tables", "*.csv"));
            var floats = new FloatMotion(content.Rows("FloatProfile"), content.Rows("FloatRule"));
            var narrowest = 1f;
            for (var beat = 0f; beat < 2f; beat += 0.01f)
            {
                var posture = Posture.Rest;
                CreatureFlourish.Swim(ref posture, CreatureFlourish.StyleOf(_settings.Swimmers, "DL-G01"), beat, floats.WingSquash("DL-G01"));
                narrowest = Mathf.Min(narrowest, posture.Stretch.x);
            }

            Assert.That(narrowest, Is.EqualTo(0.88f).Within(Tolerance));
            Assert.That(floats.Bank("DL-G02"), Is.EqualTo(14f));
        }

        [Test]
        public void Swim_Krill_RestsBetweenStrokes()
        {
            var style = CreatureFlourish.StyleOf(_settings.Swimmers, "DL-G04");
            var pulling = Posture.Rest;
            var gliding = Posture.Rest;

            CreatureFlourish.Swim(ref pulling, style, 0.09f / style.StrokeRate, 0f);
            CreatureFlourish.Swim(ref gliding, style, 0.5f / style.StrokeRate, 0f);

            Assert.That(pulling.Tilt, Is.EqualTo(style.StrokeTilt).Within(0.01f));
            Assert.That(gliding.Tilt, Is.EqualTo(0f));
        }

        [Test]
        public void Recoil_FadesOutAndEnds()
        {
            var early = Posture.Rest;
            var late = Posture.Rest;

            CreatureFlourish.Recoil(ref early, 0f, 0f, _settings);
            CreatureFlourish.Recoil(ref late, _settings.RecoilSeconds, 0f, _settings);

            Assert.That(early.Stretch.x, Is.EqualTo(0.82f).Within(Tolerance));
            Assert.That(early.Stretch.y, Is.EqualTo(1.12f).Within(Tolerance));
            Assert.That(late.Stretch, Is.EqualTo(Vector2.one));
        }

        [Test]
        public void Struggle_PullsTowardsTheHolder()
        {
            var posture = Posture.Rest;

            CreatureFlourish.Struggle(ref posture, new Vector2(-3f, 0f), 0f, _settings);

            Assert.That(posture.Shift.x, Is.EqualTo(-_settings.HeldPull).Within(Tolerance));
            Assert.That(posture.Stretch.x, Is.GreaterThan(1f));
            Assert.That(posture.Stretch.y, Is.LessThan(1f));
        }

        [TestCase(0f, 0.85f)]
        [TestCase(0.05f, 0.925f)]
        [TestCase(float.PositiveInfinity, 1f)]
        public void Pop_AfterANewPose_FillsOut(float since, float expected)
        {
            Assert.That(CreatureFlourish.Pop(since, _settings), Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void Bank_SharpTurn_StaysWithinOneAndComesBack()
        {
            var bank = 0f;
            for (var i = 0; i < 60; i++)
            {
                bank = CreatureFlourish.Bank(bank, Vector2.right, Vector2.up, 0.02f, _settings);
            }

            Assert.That(bank, Is.InRange(0.9f, 1f));
            for (var i = 0; i < 60; i++)
            {
                bank = CreatureFlourish.Bank(bank, Vector2.up, Vector2.up, 0.02f, _settings);
            }

            Assert.That(bank, Is.EqualTo(0f).Within(0.01f));
        }

        [TestCase("Area", 0f, true)]
        [TestCase("Cone", 4f, true)]
        [TestCase("Cone", 2f, false)]
        [TestCase("Dash", 6f, false)]
        public void IsWide_ByKindAndReach(string type, float length, bool expected)
        {
            var attack = new AttackView(type, Vector2.zero, Vector2.right, length, 1f, 0f, 40f, 0f, false);

            Assert.That(CreatureFlourish.IsWide(attack, _settings.WideConeLength), Is.EqualTo(expected));
        }

        [Test]
        public void BossStretch_TornLoose_ShrinksBackToItsSize()
        {
            Assert.That(CreatureFlourish.BossStretch(0f, 0f, _settings).x, Is.EqualTo(1.286f).Within(Tolerance));
            Assert.That(CreatureFlourish.BossStretch(0f, 0.5f, _settings).x, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(CreatureFlourish.BossStretch(0f, float.PositiveInfinity, _settings).x, Is.EqualTo(1f));
        }

        [Test]
        public void MoveHeight_ScreenShift_ShowsAtFullLength()
        {
            var posture = new Posture { Stretch = Vector2.one, Shift = new Vector2(0.2f, 0.1f) };
            var place = posture.MovePlane(Vector2.zero);

            var onScreen = Novent.Gameplay.Shared.Cameras.IsoView.ToScreen(place, posture.MoveHeight(0f));

            Assert.That(onScreen.x, Is.EqualTo(0.2f).Within(Tolerance));
            Assert.That(onScreen.y, Is.EqualTo(0.1f).Within(Tolerance));
        }
    }
}
