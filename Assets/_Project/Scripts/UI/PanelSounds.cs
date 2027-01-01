using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Audio;
using Novent.UI.Flow;
using Novent.UI.Screens;
using Novent.UI.Story;
using Novent.UI.Map;
using Novent.UI.Menu;
using Novent.UI.Station;
using Novent.UI.Trade;
using Novent.UI.Trips;

namespace Novent.UI
{
    /// <summary>
    /// Hears the panel stack as a whole: going from one screen to another opens, only going back to the game
    /// closes. Reports and dialogues come by themselves and are not heard.
    /// </summary>
    internal sealed class PanelSounds
    {
        private static readonly HashSet<Type> s_heard = new()
        {
            typeof(CargoPanel), typeof(WorldMapPanel), typeof(StoragePanel), typeof(WorkshopPanel), typeof(ShopPanel),
            typeof(SettingsPanel), typeof(NotebookPanel), typeof(PausePanel), typeof(RepairPanel), typeof(AirlockPanel),
            typeof(TradeMenuPanel)
        };

        private Type _last;

        /// <summary>Call once a frame, when every change of the frame is done.</summary>
        public void Follow(Type top)
        {
            if (top == _last)
            {
                return;
            }
            if (top == typeof(ConfirmPanel))
            {
                UiSounds.Cue(UiCue.ConfirmBoxOpened);
            }
            else if (top == typeof(TradeReportPanel))
            {
                UiSounds.Cue(UiCue.TradeReportOpened);
            }
            else if (top == typeof(ChapterEndPanel))
            {
                UiSounds.Cue(UiCue.ChapterEndOpened);
            }
            else if (top != null && s_heard.Contains(top))
            {
                UiSounds.Cue(UiCue.PanelOpened);
            }
            else if (top == null && s_heard.Contains(_last))
            {
                UiSounds.Cue(UiCue.PanelClosed);
            }
            _last = top;
        }
    }
}
