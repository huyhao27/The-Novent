using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DevTools;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Workshop
{
    public class WorkshopServiceTests
    {
        private const string Plate = "RCP-101";
        private const string StasisGun = "RCP-213";

        private ChapterRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new ChapterRig();
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        private string Reason(string recipeId, int count = 1)
        {
            return _rig.Workshop.CheckCraft(recipeId, count, true).Reason.Key;
        }

        [Test]
        public void CheckCraft_NotPossible_SaysWhy()
        {
            Assert.That(Reason("RPR-KH04"), Is.EqualTo("workshop.not-craftable"));
            Assert.That(Reason("RCP-601"), Is.EqualTo("workshop.not-craftable"), "trade products are made at the port");
            Assert.That(Reason(null), Is.EqualTo("workshop.not-craftable"));
            Assert.That(Reason(Plate, 0), Is.EqualTo("workshop.count-too-low"));
            Assert.That(Reason(Plate, 100), Is.EqualTo("workshop.count-too-high"));
            Assert.That(Reason(Plate), Is.EqualTo("storage.not-enough"));
            Assert.That(Reason(StasisGun), Is.EqualTo("workshop.not-craftable"));

            _rig.Dispose();
            _rig = new ChapterRig();
            Assert.That(Reason(Plate), Is.EqualTo("workshop.broken"));
        }

        [Test]
        public void Craft_Refining_MovesMaterials()
        {
            _rig.Give(new ItemAmount("RES-101", 7));

            _rig.Craft(Plate, 2);

            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(1));
            Assert.That(_rig.Storage.Count("COM-101"), Is.EqualTo(2));
        }

        [TestCase("RCP-211", "TOL-605")]
        [TestCase("RCP-212", "TOL-606")]
        [TestCase(StasisGun, GameIds.StasisGun)]
        [TestCase("RCP-214", GameIds.PlasmaRifle)]
        public void Craft_PurchaseRecipeFromBlueprintAndMaterials_IsRejected(string recipeId, string toolId)
        {
            _rig.Sell(1000, true);
            _rig.Give(
                new ItemAmount("BPR-111", 1), new ItemAmount("BPR-112", 1),
                new ItemAmount("COM-101", 9), new ItemAmount("COM-102", 9),
                new ItemAmount("COM-103", 9), new ItemAmount("COM-104", 9));

            _rig.Craft(recipeId, 1, true);

            Assert.That(_rig.Equipment.Owns(toolId), Is.False);
            Assert.That(_rig.Storage.Count("COM-101"), Is.EqualTo(9));
            Assert.That(_rig.Storage.Count("COM-102"), Is.EqualTo(9));
            Assert.That(_rig.Storage.Count("COM-103"), Is.EqualTo(9));
            Assert.That(_rig.Storage.Count("COM-104"), Is.EqualTo(9));
            Assert.That(Reason(recipeId), Is.EqualTo("workshop.not-craftable"));
            Assert.That(_rig.Workshop.MaxCraftable(recipeId, true), Is.Zero);
        }

        [TestCase(0, 0)]
        [TestCase(2, 0)]
        [TestCase(3, 1)]
        [TestCase(100, 33)]
        [TestCase(1000, 99)]
        public void MaxCraftable_ByRawInStorage_FitsWhatIsThere(int raw, int expected)
        {
            _rig.Give(new ItemAmount("RES-101", raw));

            Assert.That(_rig.Workshop.MaxCraftable(Plate, false), Is.EqualTo(expected));
        }

        [Test]
        public void MaxCraftable_BottleWithRefining_CountsRaw()
        {
            _rig.Give(new ItemAmount("COM-101", 1), new ItemAmount("RES-101", 6), new ItemAmount("RES-105", 5));

            Assert.That(_rig.Workshop.MaxCraftable("RCP-131", false), Is.Zero);
            Assert.That(_rig.Workshop.MaxCraftable("RCP-131", true), Is.EqualTo(2));
        }
    }
}
