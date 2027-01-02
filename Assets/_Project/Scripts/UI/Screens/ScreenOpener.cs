using System;
using Novent.Gameplay.Shared.Common;
using Novent.UI.Menu;
using Novent.UI.Station;
using Novent.UI.Trade;

namespace Novent.UI.Screens
{
    /// <summary>Which panel class shows which screen.</summary>
    public static class ScreenOpener
    {
        public static void Open(PanelService panels, ScreenId screen)
        {
            switch (screen)
            {
                case ScreenId.Worlds:
                    panels.Open<WorldsPanel>();
                    break;
                case ScreenId.CreateWorld:
                    panels.Open<CreateWorldPanel>();
                    break;
                case ScreenId.JoinWorld:
                    panels.Open<JoinWorldPanel>();
                    break;
                case ScreenId.Settings:
                    panels.Open<SettingsPanel>();
                    break;
                case ScreenId.Notebook:
                    panels.Open<NotebookPanel>();
                    break;
                case ScreenId.Airlock:
                    panels.Open<AirlockPanel>();
                    break;
                case ScreenId.TradeMenu:
                    panels.Open<TradeMenuPanel>();
                    break;
                case ScreenId.Sleep:
                    panels.Open<SleepPanel>();
                    break;
                case ScreenId.Loading:
                    panels.Open<LoadingPanel>();
                    break;
                case ScreenId.RepairPort:
                    panels.Open<RepairPanel>(panel => panel.ShowRoom(GameIds.RoomPort));
                    break;
                case ScreenId.HowToPlay:
                    panels.Open<HowToPlayPanel>();
                    break;
                case ScreenId.Credits:
                    panels.Open<CreditsPanel>();
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(screen), screen, "No panel shows this screen.");
            }
        }
    }
}
