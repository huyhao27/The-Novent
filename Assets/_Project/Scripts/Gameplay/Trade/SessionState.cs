using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>The data of one session, worked on by the parts of TradeSession.</summary>
    public sealed class SessionState
    {
        public SessionState(TradeBalance balance, TradeSettings settings, ProductCatalog catalog,
            PortLayout layout, TradeSaveData history, ITradeRandom random, ITradeRandom serviceRandom,
            ITradeRandom professionRandom, TradeStage stage)
        {
            Balance = balance;
            Settings = settings;
            Catalog = catalog;
            Layout = layout;
            History = history;
            Random = random;
            ServiceRandom = serviceRandom;
            ProfessionRandom = professionRandom;
            Stage = stage;
            Docks = new Dock[balance.DockCount];
            for (var i = 0; i < Docks.Length; i++)
            {
                Docks[i] = new Dock(i, IsPortBroken && i != balance.TemporaryDock);
            }
            Counter = new string[balance.CounterCapacity];
        }

        public TradeBalance Balance { get; }

        public TradeSettings Settings { get; }

        public ProductCatalog Catalog { get; }

        public PortLayout Layout { get; }

        /// <summary>What the crew has met before; written to as services come and are finished.</summary>
        public TradeSaveData History { get; }

        public ITradeRandom Random { get; }

        /// <summary>For what services hold, apart from the stream everything else draws from.</summary>
        public ITradeRandom ServiceRandom { get; }

        /// <summary>Ship appearances have their own stream so they cannot change demand.</summary>
        public ITradeRandom ProfessionRandom { get; }

        public TradeStage Stage { get; }

        public bool IsTutorial => Stage == TradeStage.Tutorial;

        public bool IsTemporary => Stage == TradeStage.Temporary;

        /// <summary>One dock, delivery only, no reputation: the tutorial and the temporary port.</summary>
        public bool IsPortBroken => IsTutorial || IsTemporary;

        public bool HasMaintenance => !IsPortBroken;

        public double Duration => IsPortBroken ? Balance.TemporaryDuration : Balance.SessionDuration;

        public Dock TemporaryBerth => Docks[Balance.TemporaryDock];

        /// <summary>Somebody on the station understands the traders.</summary>
        public bool HasInterpreter { get; set; }

        public bool HasServices => Stage == TradeStage.Stage2;

        public double Time { get; set; }

        public List<MenuItem> Menu { get; } = new();

        public Dock[] Docks { get; }

        public List<Ship> Queue { get; } = new();

        public List<Order> Orders { get; } = new();

        public string[] Counter { get; }

        public Dictionary<string, int> Stash { get; } = new();

        public Dictionary<string, int> Loaded { get; } = new();

        public Dictionary<PlayerId, string> Hands { get; } = new();

        public double Waste { get; set; }

        public SessionStats Stats { get; } = new();

        public static void Change(Dictionary<string, int> bag, string key, int delta)
        {
            bag.TryGetValue(key, out var count);
            count += delta;
            if (count == 0)
            {
                bag.Remove(key);
            }
            else
            {
                bag[key] = count;
            }
        }

        public string Hand(PlayerId player)
        {
            return Hands.TryGetValue(player, out var key) ? key : null;
        }

        /// <summary>A uniform factor in 1 ± ratio.</summary>
        public double Spread(double ratio)
        {
            return 1d + (Random.Value() * 2d - 1d) * ratio;
        }
    }
}
