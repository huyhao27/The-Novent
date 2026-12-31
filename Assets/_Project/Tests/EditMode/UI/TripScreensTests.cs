using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Storage;
using Novent.Tests.UI.Fakes;
using Novent.UI.Screens;
using Novent.UI.Trips;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class TripScreensTests
    {
        private const string Scrap = "RES-101";

        private UiText _text;
        private ContentDatabase _content;
        private FakeHost _host;
        private FakeWorld _world;
        private FakeStation _station;
        private FakeRequests _requests;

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
            _world = new FakeWorld { Local = new FakeDiver(), Current = new TripContext(1, 1u, default) };
            _station = new FakeStation();
            _requests = new FakeRequests();
        }

        [Test]
        public void Cargo_Stepper_StaysBetweenOneAndTheStack()
        {
            _world.BagItems.Add(new ItemAmount(Scrap, 3));
            var cargo = Cargo();
            var first = cargo.Build();
            Assert.That(first.Stepper.CanDecrease, Is.False);

            cargo.Step(5);
            var last = cargo.Build();

            Assert.That(last.Stepper.CanIncrease, Is.False);
            last.Primary.Pressed();
            var drop = (DropCargoRequest)_requests.Sent[0];
            Assert.That(drop.ItemId, Is.EqualTo(Scrap));
            Assert.That(drop.Quantity, Is.EqualTo(3));
        }

        [Test]
        public void Cargo_NoOxygen_CannotDropAndSaysWhy()
        {
            _world.BagItems.Add(new ItemAmount(Scrap, 1));
            _world.Local = new FakeDiver { Oxygen = 0f };

            var action = Cargo().Build().Primary;

            Assert.That(action.IsEnabled, Is.False);
            Assert.That(action.Reason, Is.EqualTo(_text.Get("ui.cargo.suffocating")));
        }

        [Test]
        public void Cargo_ManyRows_ShowsAllInDropOrderAndBottlesLast()
        {
            _world.Bottles = 1;
            _world.UsedGrams = 7200;
            for (var i = 0; i < 30; i++)
            {
                _world.BagSpecimens.Add(new Specimen
                {
                    Id = $"s{i}", SpeciesId = "DL-G01", IsLive = i != 29, WeightGrams = i == 1 ? 500 : 200
                });
            }
            var cargo = Cargo();

            var model = cargo.Build();

            Assert.That(model.Items, Has.Count.EqualTo(31));
            Assert.That(model.Items[0].Id, Is.EqualTo(ItemIds.OfSpecimen("s29")));
            Assert.That(model.Items[1].Id, Is.EqualTo(ItemIds.OfSpecimen("s1")));
            Assert.That(model.Items[2].Id, Is.EqualTo(ItemIds.OfSpecimen("s0")));
            Assert.That(model.Items[30].IconId, Is.EqualTo(GameIds.OxygenBottle));
            Assert.That(model.CapacityText, Is.EqualTo("7,2/30 kg"));
            cargo.Select(model.Items[30].Id);
            Assert.That(cargo.Build().Primary, Is.Null);
        }

        [Test]
        public void Report_OutOfOxygen_MustChooseAndSuggestsTheLiveSpecimen()
        {
            _world.LastResult = new TripResult { Outcome = TripOutcome.OutOfOxygen, IsAwaitingChoice = true };
            _world.LastResult.Items.Add(new ItemAmount(Scrap, 5));
            _world.LastResult.Specimens.Add(new Specimen { Id = "s1", SpeciesId = "DL-G01", IsLive = true, Stars = 2, WeightGrams = 900 });
            var model = Report().Build();

            Assert.That(model.CanClose, Is.False);
            model.Primary.Pressed();

            Assert.That(((KeepItemRequest)_requests.Sent[0]).SpecimenId, Is.EqualTo("s1"));
        }

        [Test]
        public void Report_QuestItemAmongTheLost_IsNeverTheChoice()
        {
            _world.LastResult = new TripResult { Outcome = TripOutcome.OutOfOxygen, IsAwaitingChoice = true };
            _world.LastResult.Items.Add(new ItemAmount(GameIds.BossCore, 1));
            _world.LastResult.Specimens.Add(new Specimen { Id = "s1", SpeciesId = "DL-G01", Stars = 1, WeightGrams = 900 });
            _world.LastResult.Specimens.Add(new Specimen { Id = "s2", SpeciesId = "DL-G01", Stars = 1, WeightGrams = 900 });
            var report = Report();
            report.Build();

            report.Select(ItemIds.OfItem(GameIds.BossCore));
            report.Build().Primary.Pressed();

            Assert.That(((KeepItemRequest)_requests.Sent[0]).SpecimenId, Is.EqualTo("s1"));
        }

        [Test]
        public void Report_Returned_CanSimplyBeClosed()
        {
            _world.LastResult = new TripResult { Outcome = TripOutcome.Returned };
            _world.LastResult.Items.Add(new ItemAmount(Scrap, 5));
            var model = Report().Build();

            model.Primary.Pressed();

            Assert.That(model.CanClose, Is.True);
            Assert.That(_host.Closed, Is.EqualTo(1));
            Assert.That(_requests.Sent, Is.Empty);
        }

        private CargoPresenter Cargo()
        {
            return new CargoPresenter(_text, _host, _world, _world, _world, _station, _station, _content, _requests);
        }

        private TripReportPresenter Report()
        {
            return new TripReportPresenter(_text, _host, _world, _content, _requests);
        }
    }
}
