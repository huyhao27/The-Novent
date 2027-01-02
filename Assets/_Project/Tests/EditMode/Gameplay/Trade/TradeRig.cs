using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Trade;
using Novent.Tests.Gameplay.Content;
using UnityEngine;

namespace Novent.Tests.Gameplay.Trade
{
    /// <summary>The trading hour over the shipped tables, with the rest of the game faked.</summary>
    internal sealed class TradeRig : IDisposable
    {
        public const float Step = 0.02f;

        public static readonly ContentDatabase Content = new(ProjectContent.Read("Tables", "*.csv"));

        public readonly FakeStorage Storage = new();
        public readonly FakeCrew Crew = new();
        public readonly FakeWalker Walker = new();
        public readonly FakeInteractions Interactions = new();
        public readonly FakeCommands Commands = new();
        public readonly FixedRandom Random = new();
        public readonly FixedRandom ServiceRandom = new();
        public readonly FixedRandom ProfessionRandom = new();
        public readonly RequestChannel Requests = new(() => PlayerId.Local);
        public readonly List<TradeEndedEvent> Ended = new();
        public readonly SaveService Save = new(new MemorySaveStore());
        public readonly TradeService Trade;

        public ITradeRandom RandomOverride;
        public ITradeRandom ServiceRandomOverride;

        public TradeRig(INetSession session = null, IRemoteWalkers remoteWalkers = null, bool clearEvents = true, Func<double> clock = null)
        {
            if (clearEvents)
            {
                EventBusRegistry.ClearAll();
            }
            session ??= new OfflineSession(7);
            var settings = new TradeSettings();
            Trade = new TradeService(Requests, Content, Storage, Crew, Crew, Crew, Save,
                () => session, _ => RandomOverride ?? Random, _ => ServiceRandomOverride ?? ServiceRandom,
                _ => ProfessionRandom, settings, clock);
            Trade.Presence = new PortControls(Trade, Walker, Interactions, Commands, Requests, settings, Trade.Balance, remoteWalkers);
            EventBus<TradeEndedEvent>.Subscribe(Ended.Add);
        }

        public TradeSession Session => (TradeSession)Trade.Session;

        public void Stock(string itemId, int quantity) => Storage.Add(itemId, quantity);

        public static MenuLine Line(string key, int quantity) => new() { ProductKey = key, Quantity = quantity };

        public void Open(params MenuLine[] menu) => Requests.Send(new OpenTradeRequest { Menu = menu });

        public void OpenTutorial() => Open(Line("CGO-101", 1));

        /// <summary>A normal session: the tutorial is behind the crew.</summary>
        public void OpenNormal(params MenuLine[] menu)
        {
            Crew.Milestones.Add(GameIds.MilestoneFirstOrder);
            Open(menu);
        }

        public void StandAt(Vector2 spot) => Walker.Position = spot;

        public void Run(float seconds)
        {
            for (var i = 0; i < Math.Round(seconds / Step); i++)
            {
                Trade.Step(Step);
            }
        }

        public bool RunUntil(Func<bool> done, float limit = 320f)
        {
            for (var i = 0; i < limit / Step; i++)
            {
                if (done())
                {
                    return true;
                }
                Trade.Step(Step);
            }
            return done();
        }

        /// <summary>Takes the first counter product an order waits for and hands it over.</summary>
        public void DeliverFirst()
        {
            var order = Session.Orders[0];
            for (var slot = 0; slot < Session.Counter.Count; slot++)
            {
                if (Session.Counter[slot] == order.ProductKey)
                {
                    StandAt(Trade.Layout.Counter(slot));
                    Requests.Send(new TakeProductRequest { CounterSlot = slot });
                    StandAt(Trade.Layout.Dock(order.Dock));
                    Requests.Send(new DeliverProductRequest { Dock = order.Dock });
                    return;
                }
            }
        }

        public void Dispose()
        {
            Trade.Dispose();
            EventBusRegistry.ClearAll();
        }
    }
}
