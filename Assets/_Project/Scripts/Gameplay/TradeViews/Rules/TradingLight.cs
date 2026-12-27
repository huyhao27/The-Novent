using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>The light of the painted trading hour. Its lamps stand where the table says.</summary>
    public sealed class TradingLight
    {
        /// <summary>Of the painting and of its row in SceneLight.csv.</summary>
        public const string Id = "KH07-giao-thuong";

        private readonly IReadOnlyList<LightSourceDef> _all;
        private readonly List<LightSourceDef> _lit = new();
        private int _taken = -1;

        private TradingLight(ITableRow row, IReadOnlyList<LightSourceDef> lamps)
        {
            _all = lamps;
            Place = new SceneLightDef(row, _lit);
            Relight(0);
        }

        /// <summary>Its lamps change with the ships.</summary>
        public SceneLightDef Place { get; }

        /// <summary>Null when the tables do not know the place.</summary>
        public static TradingLight Read(IContentDatabase content)
        {
            var row = PortPlace.RowOf(content, Id);
            return row == null ? null : new TradingLight(row, PortPlace.Lamps(content, Id, lamp => lamp));
        }

        public void Refresh(IReadOnlyList<ITradeDock> docks)
        {
            var taken = 0;
            for (var i = 0; i < docks.Count; i++)
            {
                taken |= docks[i].Ship != null ? 1 << i : 0;
            }
            if (taken != _taken)
            {
                Relight(taken);
            }
        }

        private void Relight(int taken)
        {
            _taken = taken;
            _lit.Clear();
            foreach (var lamp in _all)
            {
                var dock = DockLamps.DockOf(lamp.Id);
                if (dock == DockLamps.None || (taken & (1 << dock)) != 0)
                {
                    _lit.Add(lamp);
                }
            }
        }
    }
}
