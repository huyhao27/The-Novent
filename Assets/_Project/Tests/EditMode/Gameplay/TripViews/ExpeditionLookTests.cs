using NUnit.Framework;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.TripViews;
using Novent.Tests.Gameplay.Content;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class ExpeditionLookTests
    {
        [Test]
        public void ShareAt_ThroughTheKeel_IsFullInsideAndGoneOutside()
        {
            var pockets = new PocketTable(ProjectContent.Read("Maps", "BeltShape.json")["BeltShape"]);
            var hull = pockets.KeelFloor;

            Assert.That(BellyLight.ShareAt(hull.Center, pockets.Hollow, hull), Is.EqualTo(1f));
            Assert.That(BellyLight.ShareAt(new Vector2(213f, -45f), pockets.Hollow, hull), Is.EqualTo(0f));
            Assert.That(BellyLight.ShareAt(new Vector2(30f, 30f), pockets.Hollow, hull), Is.EqualTo(0f));
            Assert.That(BellyLight.ShareAt(new Vector2(222f, 8f), pockets.Hollow, hull), Is.InRange(0.01f, 1f));
        }

        [Test]
        public void KeyOf_LampAndItsFurniture_AreTheSame()
        {
            Assert.That(PaintedLamps.KeyOf("Đèn cUM-105 [1,8x1,1 cao 1,5]"), Is.EqualTo(PaintedLamps.KeyOf("CUM-105 [1,8x1,1 cao 1,5]")));
            Assert.That(PaintedLamps.KeyOf("Đèn và màn tru-nam"), Is.EqualTo(PaintedLamps.KeyOf("PH-C1_tru-nam")));
            Assert.That(PaintedLamps.KeyOf("Đèn sàn"), Is.Not.EqualTo(PaintedLamps.KeyOf("Đèn vách")));
        }

        [Test]
        public void IsLit_FurnitureHidden_LampGoesDarkWithTheLastOfIt()
        {
            var pieces = new[]
            {
                new PaintedPiece { Layer = PaintedLayer.Glow, Key = "a" },
                new PaintedPiece { Layer = PaintedLayer.Standing, Key = "a", DoorId = "D1" },
                new PaintedPiece { Layer = PaintedLayer.Standing, Key = "a", DoorId = "D2" },
                new PaintedPiece { Layer = PaintedLayer.Glow, Key = "b" }
            };
            var holders = PaintedLamps.HoldersOf(pieces);

            Assert.That(PaintedLamps.IsLit(holders[0], pieces, piece => piece.DoorId != "D1"), Is.True);
            Assert.That(PaintedLamps.IsLit(holders[0], pieces, piece => piece.DoorId == null), Is.False);
            Assert.That(PaintedLamps.IsLit(holders[3], pieces, piece => piece.DoorId == null), Is.True);
        }

        [Test]
        public void Wave_OnlyTheEel_Bends()
        {
            var settings = new FlourishSettings();

            Assert.That(CreatureFlourish.Wave("DL-G05", 1f, settings), Is.EqualTo(new Vector3(0.05f, 5f, 6f)));
            Assert.That(CreatureFlourish.Wave("DL-G01", 1f, settings), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void RoomCoreState_Blast_ChargesThenFires()
        {
            Assert.That(BossLook.RoomCoreState(null), Is.EqualTo(VisualStates.Default));
            Assert.That(BossLook.RoomCoreState(Blast(false)), Is.EqualTo("charge"));
            Assert.That(BossLook.RoomCoreState(Blast(true)), Is.EqualTo("fire"));
        }

        [Test]
        public void IsAtEdge_OnlyAroundTheEdgeOfTheScreen_Counts()
        {
            var half = new Vector2(10f, 5f);

            Assert.That(CaptureThreat.IsAtEdge(IsoView.PlaneRight * 3f, half), Is.False);
            Assert.That(CaptureThreat.IsAtEdge(IsoView.PlaneRight * 9f, half), Is.True);
            Assert.That(CaptureThreat.IsAtEdge(IsoView.PlaneRight * 15f, half), Is.False);
        }

        [Test]
        public void Darken_ThingAtNight_LosesLightButNotItsOpacity()
        {
            var night = new NightSettings();

            var dark = NightLook.Darken(new Color(1f, 1f, 1f, 0.5f), night);

            Assert.That(dark.a, Is.EqualTo(0.5f));
            Assert.That(dark.r, Is.EqualTo(0.55f + 0.45f * 19f / 255f).Within(1e-3f));
        }

        private static AttackView Blast(bool isActive)
        {
            return new AttackView("Area", Vector2.zero, Vector2.right, 0f, 0f, 3f, 0f, 0.5f, isActive);
        }
    }
}
