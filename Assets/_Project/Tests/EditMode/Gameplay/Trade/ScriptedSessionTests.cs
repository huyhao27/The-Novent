using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Trade;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Trade
{
    /// <summary>A full session played by a simple bot; the expected totals come from the design demo playing the same way.</summary>
    public sealed class ScriptedSessionTests
    {
        private const int DisposeSteps = 125;
        private const int ResetSteps = 75;

        private enum Hold { None, Dispose, Reset, Cool, Service }

        [TestCase(7u, 3, true, 1117, 74, 22, 8, 11668)]
        [TestCase(42u, 5, true, 1244, 82, 25, 7, 11914)]
        [TestCase(7u, 2, false, 1188, 79, 27, 0, 11798)]
        public void Bot_FullSession_MatchesTheDemoTotals(
            uint seed, int day, bool isStageTwo, int tally, int reputation, int delivered, int services, int steps)
        {
            using var rig = new TradeRig();
            if (isStageTwo)
            {
                rig.Crew.Flags.Add(StoryFlags.WasteDisposed);
                rig.Crew.Flags.Add(StoryFlags.FabricatorCooled);
            }
            rig.RandomOverride = Mulberry32.ForDay(seed, day);
            StockMenu(rig);
            rig.OpenNormal(TradeRig.Line("CGO-101", 10), TradeRig.Line("CGO-103", 6), TradeRig.Line("CGO-151:1", 3),
                TradeRig.Line("CGO-151:0", 2), TradeRig.Line("CGO-104", 6));

            var played = Play(rig.Session);

            var report = rig.Session.Close();
            Assert.AreEqual(tally, report.Tally);
            Assert.AreEqual(reputation, report.ReputationChange);
            Assert.AreEqual(delivered, report.OrdersDelivered);
            Assert.AreEqual(services, report.ServicesDone);
            Assert.AreEqual(steps, played);
        }

        private static void StockMenu(TradeRig rig)
        {
            rig.Stock("CGO-101", 2);
            rig.Stock("RES-101", 100);
            rig.Stock("RES-103", 100);
            rig.Stock("RES-105", 100);
            for (var i = 0; i < 5; i++)
            {
                rig.Storage.AddSpecimen(new Specimen { Id = "s" + i, SpeciesId = "DL-G01", IsLive = i < 3, Stars = i < 3 ? 1 : 0 });
            }
        }

        // Acts at most every other step and does one thing at a time, like a player with one pair of hands.
        private static int Play(TradeSession session)
        {
            var player = PlayerId.Local;
            var hold = Hold.None;
            var held = 0;
            var holdDock = 0;
            var isResting = true;
            var steps = 0;
            while (!session.IsOver)
            {
                if (hold != Hold.None)
                {
                    if (IsDone(session, hold, held, holdDock))
                    {
                        session.SetWork(player, TradeWork.Cooling, 0, false);
                        hold = Hold.None;
                        isResting = true;
                    }
                    else
                    {
                        held++;
                        Finish(session, hold, held, holdDock);
                    }
                }
                else if (isResting)
                {
                    isResting = false;
                }
                else
                {
                    hold = Act(session, player, ref holdDock, ref isResting);
                    if (hold != Hold.None)
                    {
                        held = 1;
                        if (hold == Hold.Cool || hold == Hold.Service)
                        {
                            session.SetWork(player, hold == Hold.Cool ? TradeWork.Cooling : TradeWork.Service, holdDock, true);
                        }
                    }
                }
                session.Step(TradeRig.Step);
                steps++;
            }
            return steps;
        }

        private static bool IsDone(TradeSession session, Hold hold, int held, int dock)
        {
            switch (hold)
            {
                case Hold.Dispose:
                    return held == DisposeSteps;
                case Hold.Reset:
                    return held == ResetSteps;
                case Hold.Cool:
                    return session.Heat <= 10f;
                default:
                    return session.Docks[dock].Ship?.Service?.State != ServiceState.Accepted;
            }
        }

        private static void Finish(TradeSession session, Hold hold, int held, int dock)
        {
            if (hold == Hold.Dispose && held == DisposeSteps)
            {
                session.DisposeWaste();
            }
            if (hold == Hold.Reset && held == ResetSteps)
            {
                session.ResetDock(dock);
            }
        }

        private static Hold Act(TradeSession session, PlayerId player, ref int holdDock, ref bool isResting)
        {
            var hand = session.Hand(player);
            if (hand != null)
            {
                var target = Dock(session, d => d.Ship?.Order?.ProductKey == hand);
                if (target >= 0)
                {
                    session.Deliver(player, target);
                }
                else
                {
                    session.Stow(player);
                }
                isResting = true;
                return Hold.None;
            }
            for (var slot = 0; slot < session.Counter.Count; slot++)
            {
                if (IsOrdered(session.Orders, session.Counter[slot]))
                {
                    session.Take(player, slot);
                    isResting = true;
                    return Hold.None;
                }
            }
            if (session.HasMaintenance && session.Waste >= 80f)
            {
                return Hold.Dispose;
            }
            if (session.HasMaintenance && session.Heat >= 50f)
            {
                return Hold.Cool;
            }
            holdDock = Dock(session, d => d.NeedsReset);
            if (holdDock >= 0)
            {
                return Hold.Reset;
            }
            var offered = Dock(session, d => d.Ship?.Service?.State == ServiceState.Offered);
            if (offered >= 0)
            {
                session.Accept(offered);
                isResting = true;
                return Hold.None;
            }
            holdDock = Dock(session, d => d.Ship?.Service?.State == ServiceState.Accepted);
            return holdDock >= 0 ? Hold.Service : Hold.None;
        }

        private static bool IsOrdered(IReadOnlyList<ITradeOrder> orders, string key)
        {
            foreach (var order in orders)
            {
                if (order.ProductKey == key)
                {
                    return true;
                }
            }
            return false;
        }

        private static int Dock(TradeSession session, System.Predicate<ITradeDock> match)
        {
            for (var i = 0; i < session.Docks.Count; i++)
            {
                if (match(session.Docks[i]))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
