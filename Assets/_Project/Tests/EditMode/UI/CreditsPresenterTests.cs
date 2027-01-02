using Novent.Tests.UI.Fakes;
using Novent.UI.Menu;
using Novent.UI.Screens;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class CreditsPresenterTests
    {
        [Test]
        public void Build_ShowsFourCreditsAndPointsToTheNotices()
        {
            var model = new CreditsPresenter(new UiText(ShippedContent.Text()), new FakeHost()).Build();

            Assert.That(model.Title, Is.EqualTo("Ghi công"));
            Assert.That(model.DetailBody.Split("\n\n"), Is.EqualTo(new[]
            {
                "'The Great Sea' by Scott Buckley - released under CC-BY 4.0. www.scottbuckley.com.au\n" +
                "Nhạc phim mở đầu đã được cắt, nối và chỉnh âm lượng. Giấy phép: https://creativecommons.org/licenses/by/4.0/",
                "Hiệu ứng phim mở đầu: Kenney Sci-Fi Sounds, CC0.",
                "Giọng tổng hợp: VieNeu-TTS.",
                "Phông chữ: Montserrat và Liberation Sans, SIL Open Font License 1.1."
            }));
            Assert.That(model.Note, Does.Contain("THIRD-PARTY-NOTICES.txt"));
        }

        [Test]
        public void Build_OffersBackAndAllowsCancel()
        {
            var host = new FakeHost();
            var presenter = new CreditsPresenter(new UiText(ShippedContent.Text()), host);
            var model = presenter.Build();

            Assert.That(presenter.Back(), Is.False);
            Assert.That(model.CanClose, Is.True);
            Assert.That(model.Primary.Text, Is.EqualTo("Về"));
            Assert.That(model.Primary.IsEnabled, Is.True);

            model.Primary.Pressed();

            Assert.That(host.Closed, Is.EqualTo(1));
        }
    }
}
