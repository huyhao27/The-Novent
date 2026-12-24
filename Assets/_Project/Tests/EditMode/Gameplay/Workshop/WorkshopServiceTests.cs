using Novent.Core.Session;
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
            Assert.That(Reason(StasisGun), Is.EqualTo("workshop.need-blueprint"));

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

        [Test]
        public void Craft_ToolFromBlueprintAndRaw_IsOwnedOnce()
        {
            _rig.Give(
                new ItemAmount("BPR-111", 1), new ItemAmount("RES-101", 9), new ItemAmount("RES-102", 9),
                new ItemAmount("RES-103", 9), new ItemAmount("RES-104", 9));

            Assert.That(Reason(StasisGun, 2), Is.EqualTo("workshop.one-tool-only"));
            _rig.Craft(StasisGun, 1, true);

            Assert.That(_rig.Equipment.Owns(GameIds.StasisGun), Is.True);
            Assert.That(_rig.Equipment.LoadoutOf(PlayerId.Local), Has.Member(GameIds.StasisGun));
            Assert.That(_rig.Storage.Count("BPR-111"), Is.EqualTo(1), "the blueprint is not used up");
            Assert.That(Reason(StasisGun), Is.EqualTo("workshop.already-owned"));
            Assert.That(_rig.Workshop.MaxCraftable(StasisGun, true), Is.Zero);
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
