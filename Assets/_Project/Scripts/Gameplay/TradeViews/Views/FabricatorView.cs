using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>The fabricator: what it makes and how far, how hot it is, and why it stands still.</summary>
    public sealed class FabricatorView
    {
        private const string Id = "PORT_Fabricator";
        private const string HotState = "hot";

        private readonly PortKit _kit;
        private readonly ISpriteView _body;
        private readonly IWorldBar _heat;
        private FabricatorState? _shown;

        public FabricatorView(PortKit kit, IPortLayout layout)
        {
            _kit = kit;
            var settings = kit.Settings;
            var spot = layout.Fabricator;
            _body = kit.CreateScenery(new Vector2(1.2f, 1.2f), 1.2f);
            _body.SetPosition(spot);
            _heat = kit.CreateBar(PortPlacement.Beside(spot, settings.HeatBarAt.y), settings.HeatBarAt.x,
                settings.LevelBarSize, hasGaugeFrame: true);
        }

        public void Refresh(ITradeSession session)
        {
            var settings = _kit.Settings;
            var state = PortReadings.Fabricator(session);
            if (state != _shown)
            {
                _shown = state;
                _body.Show(Id, state == FabricatorState.Overheated ? HotState : VisualStates.Default);
            }

            _heat.SetVisible(session.HasMaintenance);
            _heat.SetValue(session.MaxHeat > 0f ? session.DisplayHeat / session.MaxHeat : 0f);
            _heat.SetThreshold(session.MaxHeat > 0f ? session.HeatWarning / session.MaxHeat : 0f);
            _heat.SetColor(session.IsOverheated ? settings.Danger
                : session.Heat >= session.HeatWarning ? settings.Warning : settings.HeatGlow);
        }
    }
}
