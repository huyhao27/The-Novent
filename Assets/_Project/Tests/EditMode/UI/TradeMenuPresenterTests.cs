using System.Collections.Generic;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Trade;
using Novent.Tests.UI.Fakes;
using Novent.UI.Screens;
using Novent.UI.Trade;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class TradeMenuPresenterTests
    {
        private const string Scrap = "CGO-101";

        private UiText _text;
        private ContentDatabase _content;
        private FakeHost _host;
        private FakePort _port;
        private FakeRequests _requests;
        private TradeMenuPresenter _screen;

        [OneTimeSetUp]
        public void LoadContent()
        {
            _text = new UiText(ShippedContent.Text());
            _content = ShippedContent.Tables();
        }

        [SetUp]
        public void SetUp()
        {
            _host = new FakeHost();
            _port = new FakePort();
            _requests = new FakeRequests();
            foreach (var product in _content.Rows("TradeProduct"))
            {
                _port.OfferList.Add(new ProductOffer(product.Id, product.Id, -1, new TextRef("item." + product.Id), 35, 7f, 4));
            }
            _screen = new TradeMenuPresenter(_text, _host, _port, new FakeStation(), _content, _requests);
            _screen.Reset();
        }

        [Test]
        public void Open_IsSentOnlyAfterTheQuestionIsAccepted()
        {
            _screen.Activate(Scrap);
            _screen.Select(Scrap);
            _screen.Step(99);

            _screen.Build().Primary.Pressed();
            Assert.That(_requests.Sent, Is.Empty);
            _host.Question.Accepted();

            var menu = ((OpenTradeRequest)_requests.Sent[0]).Menu;
            Assert.That(menu, Has.Length.EqualTo(1));
            Assert.That(menu[0].ProductKey, Is.EqualTo(Scrap));
            Assert.That(menu[0].Quantity, Is.EqualTo(4));
        }

        [Test]
        public void Activate_MenuFull_RefusesAnotherKind()
        {
            var max = (int)_content.Number("Menu", "c1", "MaxProductTypes");
            Assume.That(_port.OfferList.Count, Is.GreaterThan(max));

            foreach (var offer in _port.OfferList)
            {
                _screen.Activate(offer.ProductKey);
            }
            var model = _screen.Build();

            Assert.That(model.Side, Has.Count.EqualTo(max));
            Assert.That(model.Items[max].IsLocked, Is.True);
        }

        [Test]
        public void Build_PortClosed_CannotOpenAndSaysWhy()
        {
            _screen.Activate(Scrap);
            _port.OpenVerdict = Verdict.No("ui.create.no-name");

            var action = _screen.Build().Primary;

            Assert.That(action.IsEnabled, Is.False);
            Assert.That(action.Reason, Is.EqualTo(_text.Get("ui.create.no-name")));
        }

        [Test]
        public void Tutorial_MenuIsFixed()
        {
            _port.Stage = TradeStage.Tutorial;
            _screen.Reset();
            _screen.Activate("CGO-102");
            _screen.Step(5);

            _screen.Build().Primary.Pressed();
            _host.Question.Accepted();

            IReadOnlyList<MenuLine> menu = ((OpenTradeRequest)_requests.Sent[0]).Menu;
            Assert.That(menu, Has.Length.EqualTo(1));
            Assert.That(menu[0].Quantity, Is.EqualTo(1));
        }
    }
}
