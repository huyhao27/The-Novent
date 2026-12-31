using System.Linq;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Tests.UI.Fakes;
using Novent.UI.Menu;
using Novent.UI.Screens;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class MainMenuPresenterTests
    {
        private WorldSummaryData _summary;
        private int _reads;
        private FakeHost _host;

        [SetUp]
        public void SetUp()
        {
            _summary = new WorldSummaryData { day = 3, phase = DayPhase.Afternoon, chapter = 1 };
            _reads = 0;
            _host = new FakeHost();
        }

        [Test]
        public void Build_NoWorld_HasNoContinue()
        {
            var ids = Menu().Build().Items.Select(item => item.Id);

            Assert.That(ids, Is.EqualTo(new[] { "new", "join", "how", "settings", "quit" }));
        }

        [Test]
        public void Build_SavedWorld_TellsDayPhaseAndChapter()
        {
            var card = Menu("Ember").Build().Items[0];

            Assert.That(card.Id, Is.EqualTo("continue"));
            Assert.That(card.Subtitle, Is.EqualTo("Ember\nNgày 3, buổi Chiều. Chương 1"));
            Assert.That(card.Value, Is.Null);
        }

        [Test]
        public void Build_SavedDuringATrip_WarnsWhatContinuingCosts()
        {
            _summary.isTripRunning = true;

            var card = Menu("Ember").Build().Items[0];

            Assert.That(card.Mark, Is.EqualTo(ItemMark.Warning));
            Assert.That(card.Value, Does.Contain("Chiều"));
        }

        [Test]
        public void Build_WorldFromBeforeSummaries_FallsBackToItsLastSave()
        {
            _summary = new WorldSummaryData();

            var card = Menu("Ember").Build().Items[0];

            Assert.That(card.Subtitle, Does.StartWith("Lần lưu: Ember"));
            Assert.That(card.Mark, Is.EqualTo(ItemMark.None));
        }

        [Test]
        public void Build_UnreadableWorld_SaysSo()
        {
            _summary = null;

            Assert.That(Menu("Ember").Build().Items[0].Mark, Is.EqualTo(ItemMark.Warning));
        }

        [Test]
        public void Build_Again_ReadsTheFileOnce()
        {
            var menu = Menu("Ember");

            menu.Build();
            menu.Build();

            Assert.That(_reads, Is.EqualTo(1));
        }

        [Test]
        public void Activate_How_OpensTheKeyList()
        {
            Menu().Activate("how");

            Assert.That(_host.Opened, Is.EqualTo(new[] { ScreenId.HowToPlay }));
            Assert.That(new HowToPlayPresenter(new UiText(ShippedContent.Text()), _host).Build().Lines, Is.Not.Empty);
        }

        [TestCase(null, 1)]
        [TestCase("", 1)]
        [TestCase("C1.9", 1)]
        [TestCase("C12.3", 12)]
        public void ChapterOf_Milestone_IsTheNumberBeforeTheDot(string milestoneId, int chapter)
        {
            Assert.That(WorldSummaries.ChapterOf(milestoneId), Is.EqualTo(chapter));
        }

        private MainMenuPresenter Menu(params string[] worlds)
        {
            var library = new FakeWorlds(worlds);
            foreach (var world in library.List())
            {
                world.Slot = "world-" + world.Name;
            }
            return new MainMenuPresenter(
                new UiText(ShippedContent.Text()), _host, library, null,
                _ =>
                {
                    _reads++;
                    return _summary;
                },
                () => { });
        }
    }
}
