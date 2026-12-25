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
        private readonly GoodsView _job;
        private readonly IWorldBar _progress;
        private readonly IWorldBar _heat;
        private readonly IWorldLabel _state;
        private FabricatorState? _shown;

        public FabricatorView(PortKit kit, IPortLayout layout)
        {
            _kit = kit;
            var settings = kit.Settings;
            var spot = layout.Fabricator;
            _body = kit.CreateScenery(new Vector2(1.2f, 1.2f), 1.2f);
            _body.SetPosition(spot);
            _state = kit.CreateLabel(spot, settings.MachineTextHeight);
            _job = new GoodsView(kit);
            PortPlacement.PlaceCard(_job.Sprite, spot, new Vector2(settings.JobIconHeight, 0f));
            _progress = kit.CreateBar(spot, settings.JobBarHeight, settings.JobBarSize);
            _heat = kit.CreateBar(PortPlacement.Beside(spot, settings.HeatBarAt.y), settings.HeatBarAt.x, settings.LevelBarSize);
        }

        public void Refresh(ITradeSession session)
        {
            var settings = _kit.Settings;
            var state = PortReadings.Fabricator(session);
            var isStopped = PortReadings.IsStopped(state);
            var color = isStopped ? settings.Danger : state == FabricatorState.Hot ? settings.Warning : settings.Text;
            if (state != _shown)
            {
                _shown = state;
                _body.Show(Id, state == FabricatorState.Overheated ? HotState : VisualStates.Default);
                _state.SetText(_kit.Texts.Get(PortReadings.TextOf(state)));
                _state.SetColor(color);
            }

            _job.Show(session.JobProductKey);
            _progress.SetVisible(session.JobProductKey != null);
            _progress.SetValue(session.JobProgress);
            _progress.SetColor(isStopped ? settings.Danger : settings.Progress);

            _heat.SetVisible(session.HasMaintenance);
            _heat.SetValue(session.MaxHeat > 0f ? session.Heat / session.MaxHeat : 0f);
            _heat.SetColor(session.IsOverheated ? settings.Danger
                : session.Heat >= session.HeatWarning ? settings.Warning : settings.Text);
        }
    }
}
