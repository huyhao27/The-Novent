using System.Collections.Generic;
using Novent.Gameplay.Map;
using Novent.Gameplay.Shared.Map;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Map
{
    public sealed class MapFogTests
    {
        private static MapScene Scene(float size = 40f)
        {
            return new MapScene
            {
                Id = SceneIds.Cinder,
                Geometry = new MapGeometry(new List<MapSolid>(), new Rect(0f, 0f, size, size))
            };
        }

        [Test]
        public void ANewWorldIsCoveredAndFlyingOpensAroundThePlayer()
        {
            var grid = new MapFog().Of(Scene());

            Assert.That(grid.Opened, Is.Empty);
            grid.Open(new Vector2(20f, 20f), 5f);

            Assert.That(grid.IsOpen(new Vector2(23f, 20f)), Is.True);
            Assert.That(grid.IsOpen(new Vector2(27f, 20f)), Is.False);
        }

        [Test]
        public void ACellOpensOnce()
        {
            var grid = new MapFog().Of(Scene());
            grid.Open(new Vector2(20f, 20f), 5f);
            var count = grid.Opened.Count;

            grid.Open(new Vector2(20f, 20f), 5f);

            Assert.That(grid.Opened.Count, Is.EqualTo(count));
        }

        [Test]
        public void OpenCellsSurviveASaveEvenWhenTheSceneGrows()
        {
            var fog = new MapFog();
            fog.Of(Scene()).Open(new Vector2(20f, 20f), 5f);

            var loaded = new MapFog();
            loaded.Restore(fog.Capture());
            var grid = loaded.Of(Scene(60f));

            Assert.That(grid.IsOpen(new Vector2(23f, 20f)), Is.True);
            Assert.That(grid.IsOpen(new Vector2(27f, 20f)), Is.False);
            Assert.That(grid.Opened.Count, Is.EqualTo(fog.Of(Scene()).Opened.Count));
        }

        [Test]
        public void ASceneNotVisitedAfterLoadingIsStillSaved()
        {
            var fog = new MapFog();
            fog.Of(Scene()).Open(new Vector2(20f, 20f), 5f);
            var loaded = new MapFog();
            loaded.Restore(fog.Capture());

            var again = loaded.Capture();

            Assert.That(again.Scenes.Count, Is.EqualTo(1));
            Assert.That(again.Scenes[0].Bits, Is.EqualTo(fog.Capture().Scenes[0].Bits));
        }

        [Test]
        public void ASaveWithoutFogOrWithBrokenFogIsCovered()
        {
            var fog = new MapFog();
            fog.Of(Scene()).Open(new Vector2(20f, 20f), 5f);

            fog.Restore(null);
            Assert.That(fog.Of(Scene()).Opened, Is.Empty);

            var broken = new SavedFog { SceneId = SceneIds.Cinder, Width = 8, Height = 8, Bits = "not base64" };
            fog.Restore(new MapFogSaveData { Scenes = new List<SavedFog> { broken } });
            Assert.That(fog.Of(Scene()).Opened, Is.Empty);
        }
    }
}
