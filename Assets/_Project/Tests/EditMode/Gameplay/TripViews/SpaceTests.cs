using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.TripViews;
using Novent.Tests.Gameplay.Content;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    /// <summary>Reads the real tables and map, so a renamed column fails here.</summary>
    public sealed class SpaceTests
    {
        private const float Tolerance = 1e-3f;

        private ContentDatabase _content;
        private SceneLightTable _lights;
        private LayerTable _layers;

        [OneTimeSetUp]
        public void SetUp()
        {
            _content = new ContentDatabase(ProjectContent.Read("Tables", "*.csv"));
            _lights = new SceneLightTable(_content);
            _layers = new LayerTable(ProjectContent.Read("Maps", "*.json")["BeltAndCinder"]);
        }

        [Test]
        public void At_BetweenTwoRows_IsTheirBlend()
        {
            var rows = _content.Rows("SpaceMood");
            var moods = new SpaceMoodTable(rows);
            var near = rows[0].Float("Distance");
            var mid = rows[1].Float("Distance");

            var mood = moods.At((near + mid) / 2f);

            Assert.That(mood.Stars, Is.EqualTo((rows[0].Float("StarPercent") + rows[1].Float("StarPercent")) / 200f).Within(Tolerance));
            Assert.That(mood.SkyTop.b, Is.EqualTo((moods.At(near).SkyTop.b + moods.At(mid).SkyTop.b) / 2f).Within(Tolerance));
        }

        [Test]
        public void At_BeyondTheRows_StaysAtTheLastOne()
        {
            var moods = new SpaceMoodTable(_content.Rows("SpaceMood"));

            Assert.That(moods.At(0f).Stars, Is.EqualTo(1f));
            Assert.That(moods.At(5000f).Vignette, Is.EqualTo(moods.At(435f).Vignette).Within(Tolerance));
        }

        // Web 164 tamTrang with the exported 60, 250 and 435 u rows.
        [TestCase(60f, 0f, 0f, 0f)]
        [TestCase(155f, 0.05f, 0.03f, 0.04f)]
        [TestCase(435f, 0.26f, 0.13f, 0.18f)]
        public void At_ThreeDistances_MatchesWeb(float distance, float vignette, float depth, float scenery)
        {
            var mood = new SpaceMoodTable(_content.Rows("SpaceMood")).At(distance);

            Assert.That(mood.Vignette, Is.EqualTo(vignette).Within(Tolerance));
            Assert.That(mood.DepthDark, Is.EqualTo(depth).Within(Tolerance));
            Assert.That(mood.SceneryDark, Is.EqualTo(scenery).Within(Tolerance));
        }

        // Web 164 lookDistance and shadowParams, with a floor 0.25 u below the play plane.
        [TestCase(0f, 0.975f, 0.7244523f, 3.825f)]
        [TestCase(0.25f, 0.825f, 0.6233659f, 8.775f)]
        [TestCase(0.50f, 0.675f, 0.5222795f, 13.725f)]
        public void Shadow_ThreeFlyingHeights_MatchesWeb(float height, float size, float alpha, float blur)
        {
            var shadow = _layers.Shadow;
            var depth = shadow.LookDepth(0.25f, height, false);

            Assert.That(shadow.SizeAt(depth), Is.EqualTo(size).Within(Tolerance));
            Assert.That(shadow.AlphaAt(depth), Is.EqualTo(alpha).Within(Tolerance));
            Assert.That(shadow.BlurAt(depth), Is.EqualTo(blur).Within(Tolerance));
            Assert.That(shadow.LookDepth(2.5f, 0f, true), Is.EqualTo(4f).Within(Tolerance));
        }

        [Test]
        public void LightAt_AnchorOfEveryZone_IsThatZone()
        {
            var zones = new BeltZones(_lights, _content.Rows("SpaceZoneTint"));

            var found = 0;
            foreach (var scene in _lights.All)
            {
                if (scene.Id.StartsWith("VG", System.StringComparison.Ordinal) && scene.HasAnchor)
                {
                    found++;
                    Assert.That(zones.LightAt(scene.Anchor), Is.SameAs(scene));
                }
            }

            Assert.That(found, Is.EqualTo(_content.Rows("SpaceZoneTint").Count));
        }

        [Test]
        public void Tint_DeepInAZone_TurnsTheSkyTowardsItsColour()
        {
            var zones = new BeltZones(_lights, _content.Rows("SpaceZoneTint"));
            _lights.TryGet("VG1", out var scene);
            var mood = new SpaceMood { SkyTop = Color.black, SkyBottom = Color.black };

            zones.Tint(ref mood, scene.Anchor, 0.1f);

            var row = _content.Rows("SpaceZoneTint")[0];
            var tint = HexColor.Parse(row.Text("TintColor"), Color.black);
            Assert.That(mood.SkyTop.r, Is.EqualTo(tint.r * row.Float("TintPercent") / 100f).Within(Tolerance));
        }

        [Test]
        public void Of_LayersOfTheMap_ReadsHeightsAndCaps()
        {
            var layer = _layers.Of("L3");

            Assert.That(layer.MinHeight, Is.EqualTo(-5f));
            Assert.That(layer.Parallax, Is.EqualTo(0.65f).Within(Tolerance));
            Assert.That(layer.Brightness, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(layer.Saturation, Is.EqualTo(0.85f).Within(Tolerance));
        }

        [Test]
        public void CoverageOf_ByPlace_FollowsTheDepthColumns()
        {
            var coverage = _layers.CoverageOf("L2");

            Assert.That(coverage.At(new Vector2(10f, 0f), true), Is.EqualTo(0.28f).Within(Tolerance));
            Assert.That(coverage.At(new Vector2(10f, 0f), false), Is.EqualTo(0.12f).Within(Tolerance));
            Assert.That(coverage.At(new Vector2(300f, 0f), false), Is.EqualTo(0.16f).Within(Tolerance));
            Assert.That(coverage.Max, Is.EqualTo(0.28f).Within(Tolerance));
        }

        [Test]
        public void DensityAt_EveryArea_FitsTheCell()
        {
            var settings = new BackdropSettings();
            for (var i = 0; i < settings.Layers.Length; i++)
            {
                var layer = new BackdropLayer(settings, _layers, i);
                for (var x = 0f; x <= 480f; x += 60f)
                {
                    Assert.That(layer.DensityAt(new Vector2(x, 0f), x < 1f), Is.InRange(0.01f, 1f), $"{layer.Id} at {x}");
                }

                var tint = layer.TintAt(Vector2.zero, true);
                Assert.That(tint.maxColorComponent, Is.InRange(0.1f, 2f));
            }
        }

        [Test]
        public void HazeOf_NoFog_StillFadesTheColour()
        {
            var layer = new BackdropLayer(new BackdropSettings(), _layers, 1);

            Assert.That(layer.HazeOf(0f), Is.EqualTo(0.15f).Within(Tolerance));
            Assert.That(layer.HazeOf(1f), Is.EqualTo(1f).Within(Tolerance));
        }
    }
}
