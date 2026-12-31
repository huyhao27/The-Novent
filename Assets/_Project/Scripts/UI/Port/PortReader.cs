using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Hud;
using UnityEngine;

namespace Novent.UI.Port
{
    /// <summary>What the port HUD says about a session. Reads only; the rules live in the Trade feature.</summary>
    public static class PortReader
    {
        private const float LowPatience = 0.5f;
        private const float DangerPatience = 0.25f;
        private const int PatienceSegments = 16;

        public static float SegmentedPatience(float ratio)
        {
            return Mathf.Ceil(Mathf.Clamp01(ratio) * PatienceSegments) / PatienceSegments;
        }

        public static bool HasDockCard(ITradeShip ship)
        {
            return ship?.State is ShipState.Waiting or ShipState.Served
                && (ship.Order != null || ship.Service?.State is ServiceState.Offered or ServiceState.Accepted);
        }

        public static string ShipNameKey(string typeId)
        {
            return typeId switch
            {
                "TA01" => "ui.port.ship.TA01",
                "TA02" => "ui.port.ship.TA02",
                _ => "ui.port.ship.unknown"
            };
        }

        public static Vector2 DockCardPosition(Rect area, Vector2 dock, Vector2 size, int index)
        {
            // Offsets from the dock rings in the desktop 1920×1080 reference.
            var offset = index switch
            {
                0 => new Vector2(-642f, 215f),
                1 => new Vector2(270f, 183f),
                _ => new Vector2(258f, -160f)
            };
            var safe = Rect.MinMaxRect(area.xMin + 32f, area.yMin + 32f, area.xMax - 32f, area.yMax - 96f);
            return ScreenAnchor.KeepInside(safe, size, new Vector2(0f, 1f), dock + offset);
        }

        /// <summary>Seconds in which the tutorial ship is announced by name.</summary>
        private const float TutorialArrivalSeconds = 5f;

        // By ServiceKind.
        private static readonly string[] s_newService =
        {
            "ui.port.advice.recharge", "ui.port.advice.hull", "ui.port.advice.diagnosis"
        };

        public static PatienceLevel LevelOf(float left, float max)
        {
            var ratio = max > 0f ? left / max : 0f;
            return ratio > LowPatience ? PatienceLevel.Enough
                : ratio > DangerPatience ? PatienceLevel.Low : PatienceLevel.Danger;
        }

        public static (bool HasJob, bool IsBlocked) FabricatorDial(ITradeSession session)
        {
            var blocked = session.Block & (TradeBlock.CounterFull | TradeBlock.WasteFull | TradeBlock.Overheated);
            return (session.JobProductKey != null, blocked != 0);
        }

        public static MachineState StateOf(ITradeSession session)
        {
            if ((session.Block & TradeBlock.Overheated) != 0 || session.IsOverheated)
            {
                return MachineState.Overheated;
            }
            if ((session.Block & TradeBlock.WasteFull) != 0)
            {
                return MachineState.WasteFull;
            }
            if ((session.Block & TradeBlock.CounterFull) != 0)
            {
                return MachineState.CounterFull;
            }
            if (session.HasMaintenance && session.Heat >= session.HeatWarning)
            {
                return MachineState.Hot;
            }
            return session.JobProductKey != null ? MachineState.Working : MachineState.Idle;
        }

        /// <summary>
        /// Products the machine still has to make, in order: open orders minus what is already finished,
        /// carried or in the machine, and only as far as material is loaded.
        /// </summary>
        public static void CollectQueue(ITradeSession session, IReadOnlyList<string> hands, List<string> into)
        {
            into.Clear();
            var ready = new Dictionary<string, int>();
            foreach (var pair in session.Stash)
            {
                ready[pair.Key] = pair.Value;
            }
            foreach (var key in session.Counter)
            {
                Count(ready, key);
            }
            foreach (var key in hands)
            {
                Count(ready, key);
            }
            Count(ready, session.JobProductKey);
            var loaded = new Dictionary<string, int>();
            foreach (var pair in session.Loaded)
            {
                loaded[pair.Key] = pair.Value;
            }
            foreach (var order in session.Orders)
            {
                if (!TakeOne(ready, order.ProductKey) && TakeOne(loaded, order.ProductKey))
                {
                    into.Add(order.ProductKey);
                }
            }
        }

        /// <summary>Menu lines still on sale first; the number of lines that did not fit is returned.</summary>
        public static int CollectMenu(ITradeSession session, int maxRows, List<ITradeMenuItem> into)
        {
            into.Clear();
            foreach (var item in session.Menu)
            {
                if (item.Remaining > 0)
                {
                    into.Add(item);
                }
            }
            foreach (var item in session.Menu)
            {
                if (item.Remaining <= 0)
                {
                    into.Add(item);
                }
            }
            if (into.Count <= maxRows)
            {
                return 0;
            }
            // The last row says how many more there are.
            var shown = Math.Max(0, maxRows - 1);
            var hidden = into.Count - shown;
            into.RemoveRange(shown, hidden);
            return hidden;
        }

        /// <summary>The one thing worth saying now; empty when the player needs no help.</summary>
        /// <param name="player">Where the local player stands; null while they are not in the port.</param>
        public static TextRef AdviceOf(ITradeSession session, string hand, IPortLayout layout, Vector2? player)
        {
            if (session.Stage == TradeStage.Tutorial)
            {
                return TutorialAdvice(session, hand);
            }
            var service = NewService(session, layout, player);
            if (service != null)
            {
                return new TextRef(s_newService[(int)service.Kind]);
            }
            switch (StateOf(session))
            {
                case MachineState.Overheated:
                    return new TextRef("ui.port.advice.overheated");
                case MachineState.WasteFull:
                    return new TextRef("ui.port.advice.waste");
                case MachineState.CounterFull:
                    return new TextRef("ui.port.advice.counter");
            }
            if (session.Queue.Count > 0)
            {
                foreach (var dock in session.Docks)
                {
                    if (dock.NeedsReset)
                    {
                        return new TextRef("ui.port.advice.reset", dock.Index + 1);
                    }
                }
            }
            return session.Stats.OrdersTaken == 0 && !HasShip(session) ? new TextRef("ui.port.advice.first-ship") : default;
        }

        /// <summary>The docked order the player stands beside while carrying something else; null when all is well.</summary>
        public static ITradeOrder WrongOrder(ITradeSession session, IPortLayout layout, Vector2 player, string hand)
        {
            if (hand == null || layout == null)
            {
                return null;
            }
            foreach (var order in session.Orders)
            {
                if (order.ProductKey != hand && (layout.Dock(order.Dock) - player).magnitude <= layout.InteractRange)
                {
                    return order;
                }
            }
            return null;
        }

        // A kind nobody has finished yet: accepted, or offered to the player standing there. The nearest one.
        private static ITradeService NewService(ITradeSession session, IPortLayout layout, Vector2? player)
        {
            ITradeService best = null;
            var nearest = float.PositiveInfinity;
            foreach (var dock in session.Docks)
            {
                var service = dock.Ship?.Service;
                if (service == null || !service.IsNew || !player.HasValue)
                {
                    continue;
                }
                var distance = (layout.Dock(dock.Index) - player.Value).magnitude;
                var isMine = service.State == ServiceState.Accepted
                    || (service.State == ServiceState.Offered && distance <= layout.InteractRange);
                if (isMine && distance < nearest)
                {
                    best = service;
                    nearest = distance;
                }
            }
            return best;
        }

        private static TextRef TutorialAdvice(ITradeSession session, string hand)
        {
            if (!HasShip(session))
            {
                if (session.Stats.OrdersDelivered > 0)
                {
                    return new TextRef("ui.port.advice.first-done");
                }
                return new TextRef(session.Time < TutorialArrivalSeconds ? "ui.port.advice.tikko" : "ui.port.advice.first-ship");
            }
            if (session.Orders.Count == 0)
            {
                return new TextRef(session.Stats.OrdersDelivered > 0 ? "ui.port.advice.first-done" : "ui.port.advice.docking");
            }
            var order = session.Orders[0];
            if (hand == order.ProductKey)
            {
                return new TextRef("ui.port.advice.deliver", order.Dock + 1);
            }
            foreach (var key in session.Counter)
            {
                if (key == order.ProductKey)
                {
                    return new TextRef("ui.port.advice.take");
                }
            }
            return new TextRef("ui.port.advice.making");
        }

        private static bool HasShip(ITradeSession session)
        {
            foreach (var dock in session.Docks)
            {
                if (dock.Ship != null)
                {
                    return true;
                }
            }
            return false;
        }

        private static void Count(Dictionary<string, int> counts, string key)
        {
            if (key != null)
            {
                counts.TryGetValue(key, out var count);
                counts[key] = count + 1;
            }
        }

        private static bool TakeOne(Dictionary<string, int> counts, string key)
        {
            if (!counts.TryGetValue(key, out var count) || count <= 0)
            {
                return false;
            }
            counts[key] = count - 1;
            return true;
        }
    }
}
