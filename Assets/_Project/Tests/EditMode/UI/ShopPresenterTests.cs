using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Shop;
using Novent.Tests.UI.Fakes;
using Novent.UI.Screens;
using Novent.UI.Station;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class ShopPresenterTests
    {
        private const string ValveEntry = "SHP-01";
        private const string ScrapEntry = "SHP-02";

        private FakeShop _shop;
        private FakeStation _station;
        private FakeHost _host;
        private FakeRequests _requests;
        private ShopPresenter _screen;

        [SetUp]
        public void SetUp()
        {
            _shop = new FakeShop();
            foreach (var row in ShippedContent.Tables().Rows("ShopEntry"))
            {
                // Backwards, so the order on screen cannot come from the table.
                _shop.OfferList.Insert(0, new ShopEntryDef(row));
            }
            _station = new FakeStation { Tally = 5000 };
            _host = new FakeHost();
            _requests = new FakeRequests();
            _screen = new ShopPresenter(new UiText(ShippedContent.Text()), _host, _shop, _station, _requests);
        }

        [Test]
        public void Build_EnginePart_ComesFirstAndIsSelected()
        {
            var model = _screen.Build();

            Assert.That(model.Items[0].Id, Is.EqualTo(ValveEntry));
            Assert.That(model.Items[0].IsSelected, Is.True);
        }

        [Test]
        public void Buy_SendsTheSelectedEntry()
        {
            _screen.Select(ScrapEntry);

            _screen.Build().Primary.Pressed();

            Assert.That(((BuyRequest)_requests.Sent[0]).EntryId, Is.EqualTo(ScrapEntry));
        }

        [Test]
        public void Buy_NothingPaidYet_DoesNotClaimSuccess()
        {
            _screen.Build().Primary.Pressed();

            Assert.That(_host.Notices, Is.Empty);
        }

        [Test]
        public void Build_SoldOut_IsLockedAndCannotBeBought()
        {
            _shop.SoldOut.Add(ValveEntry);
            _shop.BuyVerdict = Verdict.No("ui.shop.sold-out");

            var model = _screen.Build();

            Assert.That(model.Items[0].Mark, Is.EqualTo(ItemMark.Locked));
            Assert.That(model.Primary.IsEnabled, Is.False);
            Assert.That(model.Primary.Reason, Is.Not.Empty);
        }
    }
}
