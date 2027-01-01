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
        public void Build_NoWorld_StartsWithTheWebIntro()
        {
            var model = Menu().Build();

            Assert.That(model.Items.Select(item => item.Id), Is.EqualTo(new[] { "new", "join", "how", "settings", "credits", "quit" }));
            Assert.That(model.Items.Select(item => item.Title), Is.EqualTo(new[] { "Bắt đầu", "Tham gia", "Cách chơi", "Cài đặt", "Ghi công", "Thoát" }));
            Assert.That(model.Items[0].Subtitle, Is.EqualTo("Trạm hỏng rồi. Ra ngoài nhặt đồ về sửa."));
            Assert.That(model.PictureId, Is.EqualTo("MENU_Background"));
            Assert.That(model.Lines, Is.Empty);
        }

        [Test]
        public void Build_SavedWorld_ShowsContinueThenNewWorldWithDayAndPhase()
        {
            var model = Menu("Ember").Build();
            var card = model.Items[0];

            Assert.That(model.Items.Select(item => item.Id), Is.EqualTo(new[] { "continue", "new", "worlds", "join", "how", "settings", "credits", "quit" }));
            Assert.That(model.Items.Select(item => item.Title), Is.EqualTo(new[] { "Chơi tiếp", "Thế giới mới", "Thế giới đã lưu", "Tham gia", "Cách chơi", "Cài đặt", "Ghi công", "Thoát" }));
            Assert.That(card.Subtitle, Is.EqualTo("Ember, ngày 3, buổi Chiều"));
            Assert.That(card.Value, Is.Null);
            Assert.That(model.Lines, Is.Empty);
        }

        [Test]
        public void Build_SavedDuringATrip_WarnsWhatContinuingCosts()
        {
            _summary.isTripRunning = true;

            var card = Menu("Ember").Build().Items[0];

            Assert.That(card.Mark, Is.EqualTo(ItemMark.Warning));
            Assert.That(card.Value, Is.EqualTo("Chuyến dở sẽ mất đồ và mất pha Chiều"));
            Assert.That(card.Subtitle, Is.Null);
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
        public void Build_UnreadableWorld_OffersNewWorldWithWarning()
        {
            _summary = null;

            var card = Menu("Ember").Build().Items[0];

            Assert.That(card.Id, Is.EqualTo("new"));
            Assert.That(card.Subtitle, Is.EqualTo("Bản lưu hỏng"));
        }

        [TestCase(4, 782f)]
        [TestCase(6, 898f)]
        public void LayoutRow_Quit_StaysNearTheTankBase(int row, float top)
        {
            Assert.That(MainMenuPanel.LayoutRow(0, false), Is.EqualTo(462f));
            Assert.That(MainMenuPanel.LayoutRow(row, true), Is.EqualTo(top));
        }

        [TestCase("worlds", ScreenId.Worlds)]
        [TestCase("join", ScreenId.JoinWorld)]
        public void Activate_CoopEntries_OpenTheirScreens(string id, ScreenId expected)
        {
            Menu("Ember").Activate(id);

            Assert.That(_host.Opened, Does.Contain(expected));
        }

        [Test]
        public void Activate_Quit_AsksBeforeQuitting()
        {
            Menu().Activate("quit");

            Assert.That(_host.Question.Title, Is.EqualTo("Thoát game?"));
            Assert.That(_host.Question.Body, Is.EqualTo("Tiến trình đã lưu vẫn còn"));
            Assert.That(_host.Question.AcceptText, Is.EqualTo("Thoát"));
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

        [Test]
        public void Activate_Credits_OpensTheCreditsScreen()
        {
            Menu().Activate("credits");

            Assert.That(_host.Opened, Is.EqualTo(new[] { ScreenId.Credits }));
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
