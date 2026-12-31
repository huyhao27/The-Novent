using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>The two machines that keep the fabricator running: cooling and the waste compactor.</summary>
    public sealed class CareView
    {
        private const string CoolingId = "PORT_CoolingUnit";
        private const string WasteId = "PORT_WasteBin";
        private const string FullState = "full";

        private readonly PortKit _kit;
        private readonly float _wasteWarning;
        private readonly IWorldLabel _cooling;
        private readonly ISpriteView _bin;
        private readonly IWorldBar _level;
        private bool? _isNearlyFull;

        /// <param name="wasteWarning">Share of the capacity from which the bin counts as nearly full.</param>
        public CareView(PortKit kit, IPortLayout layout, float wasteWarning)
        {
            _kit = kit;
            _wasteWarning = wasteWarning;
            var settings = kit.Settings;
            var unit = kit.CreateScenery(new Vector2(0.9f, 0.9f), 0.9f);
            unit.Show(CoolingId, VisualStates.Default);
            unit.SetPosition(layout.Cooling);
            _cooling = kit.CreateLabel(layout.Cooling, -0.55f);
            _cooling.SetText(kit.Texts.Get("tradeviews.cooling"));

            _bin = kit.CreateScenery(new Vector2(0.9f, 0.9f), 0.3f);
            _bin.SetPosition(layout.Waste);
            _level = kit.CreateBar(PortPlacement.Beside(layout.Waste, settings.WasteBarAt.y), settings.WasteBarAt.x,
                settings.LevelBarSize, hasGaugeFrame: true);
            _level.SetThreshold(wasteWarning);
        }

        public void Refresh(ITradeSession session)
        {
            var settings = _kit.Settings;
            var isHot = session.HasMaintenance && session.Heat >= session.HeatWarning;
            _cooling.SetColor(!session.HasMaintenance ? settings.Dim : isHot ? settings.Warning : settings.Text);

            var share = session.WasteCapacity > 0f ? session.Waste / session.WasteCapacity : 0f;
            var isFull = (session.Block & TradeBlock.WasteFull) != 0;
            var isNearlyFull = isFull || share >= _wasteWarning;
            var color = !session.HasMaintenance ? settings.Dim
                : isFull ? settings.Danger : isNearlyFull ? settings.Warning : settings.WasteColor;
            if (isNearlyFull != _isNearlyFull)
            {
                _isNearlyFull = isNearlyFull;
                _bin.Show(WasteId, isNearlyFull ? FullState : VisualStates.Default);
            }
            _level.SetVisible(session.HasMaintenance);
            _level.SetValue(share);
            _level.SetColor(color);
        }
    }
}
