using System.Collections.Generic;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Trade
{
    public sealed class MenuPlanTests
    {
        private TradeRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new TradeRig();
            _rig.Crew.Milestones.Add("C1.8");
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        [Test]
        public void PlanMenu_WithStockedProducts_UsesThemBeforeMaterials()
        {
            _rig.Stock("CGO-101", 3);
            _rig.Stock("RES-101", 40);

            var plan = _rig.Trade.PlanMenu(new[] { TradeRig.Line("CGO-101", 10) });

            Assert.IsTrue(plan.Verdict.IsOk);
            Assert.AreEqual(3, plan.FromStock[0].Quantity);
            Assert.AreEqual(28, plan.Materials[0].Quantity);
        }

        [Test]
        public void PlanMenu_WithTooLittleMaterial_ReportsTheShortfallAndTakesNothing()
        {
            _rig.Stock("RES-101", 5);

            var plan = _rig.Trade.PlanMenu(new[] { TradeRig.Line("CGO-101", 2) });
            _rig.Open(TradeRig.Line("CGO-101", 2));

            Assert.AreEqual("trade.menu.missing", plan.Verdict.Reason.Key);
            Assert.AreEqual(3, plan.Missing[0].Quantity);
            Assert.IsNull(_rig.Trade.Session);
            Assert.AreEqual(5, _rig.Storage.Count("RES-101"));
        }

        [Test]
        public void PlanMenu_WithFiveFamilies_IsRejected()
        {
            var plan = _rig.Trade.PlanMenu(new[]
            {
                TradeRig.Line("CGO-101", 1), TradeRig.Line("CGO-115", 1), TradeRig.Line("CGO-116", 1),
                TradeRig.Line("CGO-161:0", 1), TradeRig.Line("CGO-162:0", 1)
            });

            Assert.AreEqual("trade.menu.tooMany", plan.Verdict.Reason.Key);
        }

        [Test]
        public void PlanMenu_WithQualitiesOfOneSpecies_CountsOneFamilyAndTakesMatchingSpecimens()
        {
            _rig.Storage.AddSpecimen(new Specimen { Id = "a", SpeciesId = "DL-G01", IsLive = true, Stars = 1 });
            _rig.Storage.AddSpecimen(new Specimen { Id = "b", SpeciesId = "DL-G01", IsLive = false });
            foreach (var material in new[] { "RES-101", "RES-102", "RES-103", "RES-105" })
            {
                _rig.Stock(material, 10);
            }

            var plan = _rig.Trade.PlanMenu(new[]
            {
                TradeRig.Line("CGO-161:1", 1), TradeRig.Line("CGO-161:0", 1), TradeRig.Line("CGO-101", 1),
                TradeRig.Line("CGO-115", 1), TradeRig.Line("CGO-116", 1)
            });

            Assert.IsTrue(plan.Verdict.IsOk);
            CollectionAssert.AreEqual(new[] { "a", "b" }, plan.SpecimenIds);
        }

        [Test]
        public void PlanMenu_TwoIngredients_TakesTheSpecimenAndTheMaterial()
        {
            _rig.Storage.AddSpecimen(new Specimen { Id = "a", SpeciesId = "DL-G01", IsLive = true, Stars = 2 });

            var missing = _rig.Trade.PlanMenu(new[] { TradeRig.Line("CGO-161:2", 1) });
            _rig.Stock("RES-103", 3);
            _rig.OpenNormal(TradeRig.Line("CGO-161:2", 1));

            Assert.AreEqual("RES-103", missing.Missing[0].ItemId);
            Assert.IsEmpty(_rig.Storage.Specimens);
            Assert.AreEqual(2, _rig.Storage.Count("RES-103"));
        }

        [Test]
        public void Offers_AfterOtherLines_ShareMaterialsAndKeepListedLines()
        {
            _rig.Stock("RES-101", 8);
            _rig.Stock("RES-105", 4);

            var offers = _rig.Trade.Offers(new[] { TradeRig.Line("CGO-101", 2), TradeRig.Line("CGO-116", 1) });

            var max = new Dictionary<string, int>();
            foreach (var offer in offers)
            {
                max[offer.ProductKey] = offer.Max;
            }
            Assert.AreEqual(1, max["CGO-101"]);
            Assert.AreEqual(0, max["CGO-116"]);
        }

        [Test]
        public void PlanMenu_EmptyMenu_IsRejected()
        {
            Assert.AreEqual("trade.menu.empty", _rig.Trade.PlanMenu(new MenuLine[0]).Verdict.Reason.Key);
        }

        [Test]
        public void PlanMenu_TutorialWithoutMaterial_IsStillOk()
        {
            _rig.Crew.Milestones.Clear();

            var plan = _rig.Trade.PlanMenu(new[] { TradeRig.Line("CGO-101", 1) });

            Assert.IsTrue(plan.Verdict.IsOk);
            Assert.AreEqual(4, plan.Missing[0].Quantity);
        }

        [Test]
        public void Offers_ListOnlyWhatStorageCanFill()
        {
            _rig.Stock("RES-101", 9);

            var offers = _rig.Trade.Offers();

            Assert.AreEqual(1, offers.Count);
            Assert.AreEqual(2, offers[0].Max);
            Assert.AreEqual(35, offers[0].Price);
        }
    }
}
