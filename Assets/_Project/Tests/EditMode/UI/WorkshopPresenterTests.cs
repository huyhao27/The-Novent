using System.Linq;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DevTools;
using Novent.Tests.Gameplay.Chapter;
using Novent.Tests.UI.Fakes;
using Novent.UI.Screens;
using Novent.UI.Station;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class WorkshopPresenterTests
    {
        [Test]
        public void Buy_MissingRefinedMaterials_WaitsForConfirmation()
        {
            using var rig = new ChapterRig();
            rig.Cheat(DevCheat.RepairRoom, GameIds.RoomWorkshop);
            rig.Cheat(DevCheat.ReachMilestone, GameIds.MilestoneFirstOrder);
            rig.Storage.AddTally(150);
            rig.Give(new ItemAmount("COM-102", 1), new ItemAmount("RES-101", 6));
            var host = new FakeHost();
            var screen = new WorkshopPresenter(new UiText(rig.Texts), host, rig.Workshop, rig.Equipment,
                rig.Storage, rig.Planner, rig.Content, rig.Requests);

            screen.SelectTab("tools");
            var purchaseRecipes = new[] { "RCP-211", "RCP-212", "RCP-213", "RCP-214" };
            Assert.That(screen.Build().Items.Select(item => item.Id).Intersect(purchaseRecipes), Is.Empty);
            screen.SelectTab("upgrades");
            screen.Select("TOL-605");
            var model = screen.Build();
            Assert.That(model.Primary.IsEnabled, Is.False);
            Assert.That(model.Secondary, Is.Not.Null);

            model.Secondary.Pressed();

            Assert.That(host.Question, Is.Not.Null);
            Assert.That(rig.Equipment.Owns("TOL-605"), Is.False);
            Assert.That(rig.Storage.Tally, Is.EqualTo(150));
            Assert.That(rig.Storage.Count("RES-101"), Is.EqualTo(6));

            host.Question.Accepted();

            Assert.That(rig.Equipment.Owns("TOL-605"), Is.True);
            Assert.That(rig.Storage.Tally, Is.Zero);
            Assert.That(rig.Storage.Items, Is.Empty);
        }
    }
}
