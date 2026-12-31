using System;
using System.Collections.Generic;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.StationViews;
using Novent.Gameplay.Trade;
using Novent.Gameplay.TradeViews;
using Novent.Tests.Gameplay.Content;
using Novent.Tests.Gameplay.Trade;
using Novent.UI.Port;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TradeViews
{
    public sealed class PortViewsTests
    {
        private static readonly GameText s_texts = new(ProjectContent.Read("Text", "*.csv"));

        private readonly PortViewsSettings _settings = new();
        private TradeRig _rig;

        private IPortLayout Layout => _rig.Trade.Layout;

        [SetUp]
        public void SetUp()
        {
            _rig = new TradeRig();
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
        }

        [Test]
        public void DockSide_DefaultLayout_OpensNorthEastSouth()
        {
            Assert.That(DockSide.Of(Layout, 0).FrameState, Is.EqualTo("North"));
            Assert.That(DockSide.Of(Layout, 1).FrontState, Is.EqualTo("East_Front"));
            Assert.That(DockSide.Of(Layout, 1).IsShipTurned);
            Assert.That(DockSide.Of(Layout, 2).Outward, Is.EqualTo(Vector2.down));
        }

        [Test]
        public void Walls_Always_LeaveTheFloorAndEveryDockOpen()
        {
            foreach (var wall in PortWalls.Build(Layout, _settings))
            {
                var area = new Rect(wall.Center - wall.Size * 0.5f, wall.Size);
                Assert.That(Shrink(Layout.Floor).Overlaps(area), Is.False, wall.Id);
                for (var i = 0; i < Layout.DockCount; i++)
                {
                    var outward = DockSide.Of(Layout, i).Outward;
                    for (var step = 0f; step < 4f; step += 0.1f)
                    {
                        Assert.That(area.Contains(Layout.Dock(i) + outward * step), Is.False, $"{wall.Id} blocks dock {i}");
                    }
                }
            }
        }

        [Test]
        public void Walls_TowardsTheCamera_AreLow()
        {
            foreach (var wall in PortWalls.Build(Layout, _settings))
            {
                var isNear = wall.Center.x < Layout.Floor.xMin || wall.Center.y < Layout.Floor.yMin;
                Assert.That(wall.Height, Is.EqualTo(isNear ? _settings.NearWallHeight : _settings.FarWallHeight), wall.Id);
            }
        }

        [Test]
        public void Cards_OfEveryDock_SitOutsideTheirDockAndFitTheDesktop()
        {
            var half = new Vector2(_settings.CameraSize * 1.6f, _settings.CameraSize);
            var area = new Rect(-864f, -540f, 1728f, 1080f);
            var card = new Vector2(300f, 144f);
            for (var i = 0; i < Layout.DockCount; i++)
            {
                var dock = IsoView.ToScreen(Layout.Dock(i) - Layout.Floor.center - _settings.CameraShift)
                    * (area.height / (2f * half.y));
                var top = PortReader.DockCardPosition(area, dock, card, i);
                Assert.That(top.x, Is.GreaterThanOrEqualTo(area.xMin));
                Assert.That(top.x + card.x, Is.LessThanOrEqualTo(area.xMax));
                Assert.That(top.y - card.y, Is.GreaterThanOrEqualTo(area.yMin));
                Assert.That(top.y, Is.LessThanOrEqualTo(area.yMax));
                Assert.That(i == 0 ? top.x + card.x < dock.x : top.x > dock.x, Is.True, $"dock {i + 1}");
            }
            var last = IsoView.ToScreen(_settings.QueueStart + _settings.QueueStep * (_settings.QueueShown - 1));
            Assert.That(last.x, Is.LessThan(half.x));
        }

        [Test]
        public void Names_OfEveryProductKey_MatchTheTradeRules()
        {
            foreach (var product in new ProductCatalog(TradeRig.Content, 10).All)
            {
                Assert.That(PortReadings.NameOf(product.Key).ToString(), Is.EqualTo(product.Name.ToString()));
                Assert.That(PortReadings.ProductIdOf(product.Key), Is.EqualTo(product.ProductId));
                Assert.That(PortReadings.StarOf(product.Key), Is.EqualTo(product.Star));
                Assert.That(s_texts.Get(PortReadings.NameOf(product.Key)), Does.Not.Contain("{0}"));
            }
        }

        [Test]
        public void ShipMotion_WholeVisit_SlidesInStaysAndSlidesOut()
        {
            Stock("CGO-101", 1);
            _rig.OpenTutorial();
            var motion = new ShipMotion();
            var dock = _rig.Session.Docks;
            Assert.That(_rig.RunUntil(() => ShipIn(dock) != null));
            Assert.That(dock[0].IsClosed, Is.True);
            Assert.That(dock[1].IsClosed, Is.True);
            Assert.That(dock[2].IsClosed, Is.False);
            Assert.That(ShipIn(dock), Is.SameAs(dock[2].Ship));

            var last = motion.Read(ShipIn(dock));
            Assert.That(last, Is.EqualTo(1f).Within(0.02f));
            while (ShipIn(dock).State == ShipState.Docking)
            {
                var away = motion.Read(ShipIn(dock));
                Assert.That(away, Is.LessThanOrEqualTo(last));
                last = away;
                _rig.Run(TradeRig.Step);
            }
            Assert.That(last, Is.LessThan(0.05f));
            Assert.That(motion.Read(ShipIn(dock)), Is.Zero);

            Assert.That(_rig.RunUntil(() => _rig.Session.JobProductKey == null && Array.Exists(ToArray(_rig.Session.Counter), k => k != null)));
            _rig.DeliverFirst();
            Assert.That(motion.Read(ShipIn(dock)), Is.Zero);
            Assert.That(PortReadings.IsSayingGoodbye(_rig.Session, ShipIn(dock), true), Is.True);
            Assert.That(PortReadings.IsSayingGoodbye(_rig.Session, ShipIn(dock), false), Is.False);

            Assert.That(_rig.RunUntil(() => ShipIn(dock)?.State == ShipState.Undocking));
            Assert.That(motion.Read(ShipIn(dock)), Is.LessThan(0.05f));
            _rig.Run(1f);
            Assert.That(motion.Read(ShipIn(dock)), Is.GreaterThan(0.4f));
        }

        [Test]
        public void Fabricator_UntouchedEvening_GoesThroughWorkToAStop()
        {
            Stock("CGO-101", 12);
            Stock("CGO-115", 12);
            _rig.OpenNormal(TradeRig.Line("CGO-101", 12), TradeRig.Line("CGO-115", 12));
            Assert.That(PortReadings.Fabricator(_rig.Session), Is.EqualTo(FabricatorState.Idle));

            var seen = new HashSet<FabricatorState>();
            for (var i = 0; i < 200 / TradeRig.Step && _rig.Session != null; i++)
            {
                seen.Add(PortReadings.Fabricator(_rig.Session));
                _rig.Trade.Step(TradeRig.Step);
            }

            Assert.That(seen, Does.Contain(FabricatorState.Working));
            Assert.That(PortReadings.IsStopped(FabricatorState.Hot), Is.False);
            Assert.That(PortReadings.IsStopped(FabricatorState.CounterFull));
        }

        [Test]
        public void Texts_OfEveryReading_Exist()
        {
            foreach (FabricatorState state in Enum.GetValues(typeof(FabricatorState)))
            {
                Assert.That(s_texts.Has(PortReadings.TextOf(state).Key), state.ToString());
            }
            foreach (var key in new[]
            {
                "stash", "cooling", "waste", "waste-warning", "waste-full", "queue"
            })
            {
                Assert.That(s_texts.Has("tradeviews." + key), key);
            }
            foreach (ServiceKind kind in Enum.GetValues(typeof(ServiceKind)))
            {
                var service = new ShipService(kind, ServiceTiming.BeforeDelivery, 25d, new TradeSaveData());
                Assert.That(s_texts.Has(PortReadings.ServiceTextKey(service)), $"{kind} offered");
                service.State = ServiceState.Accepted;
                Assert.That(s_texts.Has(PortReadings.ServiceTextKey(service)), $"{kind} accepted");
                service.Pause = 0.5d;
                Assert.That(s_texts.Has(PortReadings.ServiceTextKey(service)), $"{kind} missed");
            }
        }

        [Test]
        public void DockTextKey_OnlyUnavailableDocksHaveLabels()
        {
            var dock = new Dock(0);
            Assert.That(TradeCardReadings.DockTextKey(dock), Is.Null);
            foreach (ShipState state in Enum.GetValues(typeof(ShipState)))
            {
                dock.Ship = new Ship(1, "TA01") { State = state };
                Assert.That(TradeCardReadings.DockTextKey(dock), Is.Null, state.ToString());
            }
            dock.NeedsReset = true;
            Assert.That(s_texts.Get(TradeCardReadings.DockTextKey(dock), 1), Is.EqualTo("Dock 1: khóa cập kẹt"));

            var closed = new Dock(1, isClosed: true) { NeedsReset = true };
            Assert.That(s_texts.Get(TradeCardReadings.DockTextKey(closed), 2), Is.EqualTo("Dock 2: chưa sửa"));
        }

        [Test]
        public void PortKit_FloorLabelsHaveAPlateAndMachineTubesHaveAThreshold()
        {
            var root = new GameObject("Port markers");
            try
            {
                var kit = new PortKit(null, new WorldMarkers(null), s_texts, _settings, root.transform, true);
                var label = (WorldLabel)kit.CreateLabel(Vector2.zero, 0f);
                Assert.That(label.transform.Find("Plate"), Is.Not.Null);
                var tube = (WorldBar)kit.CreateBar(Vector2.zero, 0f, new Vector2(0.2f, 1f), hasGaugeFrame: true);
                tube.SetValue(0.1f);
                tube.SetThreshold(0.7f);
                Assert.That(tube.transform.Find("Warning Threshold").localPosition.y, Is.EqualTo(0.2f).Within(0.001f));
                Assert.That(tube.transform.Find("Fill").localScale.y, Is.EqualTo(0.1f).Within(0.001f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void AddDisc_CounterBackingFacesTheCamera()
        {
            var batch = new ShapeBatch();
            var center = new Vector3(1f, 2f, 3f);
            batch.AddDisc(center, 0.4f, Color.white);
            Assert.That(batch.Vertices[0], Is.EqualTo(center));
            Assert.That(batch.Triangles.Count, Is.GreaterThan(0));
            for (var i = 1; i < batch.Vertices.Count; i++)
            {
                var offset = batch.Vertices[i] - center;
                Assert.That(offset.magnitude, Is.EqualTo(0.4f).Within(0.001f));
                Assert.That(Vector3.Dot(offset, IsoView.Forward), Is.EqualTo(0f).Within(0.001f));
            }
        }

        [Test]
        public void OrderPatience_OpenOrder_UsesOnlyTheBarRatio()
        {
            var order = new Order(1, 0, null, 20d) { Left = 5d };

            Assert.That(TradeCardReadings.OrderPatience(order), Is.EqualTo(0.25f));
            Assert.That(TradeCardReadings.OrderPatience(null), Is.Null);
            Assert.That(s_texts.Has("tradeviews.seconds"), Is.False);
            Assert.That(s_texts.Has("ui.port.seconds"), Is.False);
        }

        [TestCase(ServiceState.Offered)]
        [TestCase(ServiceState.Accepted)]
        public void ServicePatience_AfterDelivery_UsesItsOwnBar(ServiceState state)
        {
            var service = new ShipService(ServiceKind.Hull, ServiceTiming.BeforeDelivery, 20d, new TradeSaveData())
                { State = state, Left = 10d };
            var ship = new Ship(1, "TA01") { State = ShipState.Waiting, Service = service };
            Assert.That(TradeCardReadings.ServicePatience(ship), Is.Null);

            ship.State = ShipState.Served;
            service.Timing = ServiceTiming.AfterDelivery;

            Assert.That(TradeCardReadings.ServicePatience(ship), Is.EqualTo(0.5f));
            service.State = ServiceState.Done;
            Assert.That(TradeCardReadings.ServicePatience(ship), Is.Null);
        }

        [Test]
        public void PatienceColor_FallingShare_ChangesAtHalfAndAQuarter()
        {
            Assert.That(_settings.PatienceColor(0.6f), Is.EqualTo(_settings.Progress));
            Assert.That(_settings.PatienceColor(0.4f), Is.EqualTo(_settings.Warning));
            Assert.That(_settings.PatienceColor(0.2f), Is.EqualTo(_settings.Danger));
        }

        private void Stock(string productId, int portions)
        {
            foreach (var input in TradeRig.Content.Recipes.Get(TradeRig.Content.TradeProducts.Get(productId).RecipeId).Inputs)
            {
                _rig.Stock(input.ItemId, input.Quantity * portions);
            }
        }

        private static ITradeShip ShipIn(IReadOnlyList<ITradeDock> docks)
        {
            foreach (var dock in docks)
            {
                if (dock.Ship != null)
                {
                    return dock.Ship;
                }
            }
            return null;
        }

        private static string[] ToArray(IReadOnlyList<string> slots)
        {
            var result = new string[slots.Count];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = slots[i];
            }
            return result;
        }

        private static Rect Shrink(Rect area)
        {
            const float margin = 0.01f;
            return new Rect(area.x + margin, area.y + margin, area.width - margin * 2f, area.height - margin * 2f);
        }
    }
}
