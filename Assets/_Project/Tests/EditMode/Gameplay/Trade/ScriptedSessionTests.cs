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
    /// <summary>A full session played by a simple bot; the expected totals pin this build since U-114 (repaired ships stay a second), not the design demo.</summary>
    public sealed class ScriptedSessionTests
    {
        private const int DisposeSteps = 125;
        private const int ResetSteps = 75;
        private const int SealSteps = 60;
        private const int NoBoard = -1;

        private enum Hold { None, Dispose, Reset, Cool, Charge, Seal }

        [TestCase(7u, 3, true, 1251, 72, 22, 6, 11675)]
        [TestCase(42u, 5, true, 1482, 84, 25, 9, 11798)]
        [TestCase(7u, 2, false, 1390, 80, 27, 0, 11848)]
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
            rig.ServiceRandomOverride = Mulberry32.ServicesForDay(seed, day);
            StockMenu(rig);
            rig.OpenNormal(TradeRig.Line("CGO-101", 10), TradeRig.Line("CGO-116", 6), TradeRig.Line("CGO-161:1", 3),
                TradeRig.Line("CGO-161:0", 2), TradeRig.Line("CGO-115", 6));

            var played = Play(rig.Session);

            var report = rig.Session.Close();
            // Compared together so one run shows every total to pin again.
            Assert.AreEqual((tally, reputation, delivered, services, steps),
                (report.Tally, report.ReputationChange, report.OrdersDelivered, report.ServicesDone, played));
        }

        private static void StockMenu(TradeRig rig)
        {
            rig.Stock("CGO-101", 2);
            rig.Stock("RES-101", 100);
            rig.Stock("RES-102", 100);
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
            var board = NoBoard;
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
                    hold = Act(session, player, ref holdDock, ref board, ref isResting);
                    if (hold != Hold.None)
                    {
                        held = 1;
                        if (hold == Hold.Cool || hold == Hold.Charge)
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
                case Hold.Seal:
                    return held == SealSteps || session.Docks[dock].Ship?.Service?.State != ServiceState.Accepted;
                default:
                    var service = session.Docks[dock].Ship?.Service;
                    return service?.State != ServiceState.Accepted
                        || service.Progress >= (service.ZoneStart + service.ZoneEnd) / 2f;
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
            if (hold == Hold.Seal && held == SealSteps)
            {
                session.SealLeak(dock, FirstOpenLeak(session.Docks[dock].Ship.Service));
            }
        }

        private static Hold Act(
            TradeSession session, PlayerId player, ref int holdDock, ref int board, ref bool isResting)
        {
            // Everything but reading the board walks away from it.
            var openBoard = board;
            board = NoBoard;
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
                board = session.Docks[offered].Ship.Service.Kind == ServiceKind.Diagnosis ? offered : NoBoard;
                isResting = true;
                return Hold.None;
            }
            holdDock = Dock(session, d => d.Ship?.Service?.State == ServiceState.Accepted);
            return holdDock >= 0 ? Serve(session, holdDock, openBoard, ref board, ref isResting) : Hold.None;
        }

        private static Hold Serve(TradeSession session, int dock, int openBoard, ref int board, ref bool isResting)
        {
            var service = session.Docks[dock].Ship.Service;
            switch (service.Kind)
            {
                case ServiceKind.Recharge:
                    return Hold.Charge;
                case ServiceKind.Hull:
                    return Hold.Seal;
            }
            if (openBoard == dock)
            {
                session.PickModule(dock, service.FaultyModule);
            }
            else
            {
                board = dock;
            }
            isResting = true;
            return Hold.None;
        }

        private static int FirstOpenLeak(ITradeService service)
        {
            for (var i = 0; i < service.Leaks.Count; i++)
            {
                if (!service.Leaks[i].IsSealed)
                {
                    return i;
                }
            }
            return -1;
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
