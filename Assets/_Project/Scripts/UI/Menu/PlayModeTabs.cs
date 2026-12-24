using System;
using System.Collections.Generic;
using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    /// <summary>The alone / online / LAN choice, shared by "worlds" and "new world".</summary>
    public static class PlayModeTabs
    {
        private static readonly PlayMode[] s_modes = { PlayMode.Alone, PlayMode.HostOnline, PlayMode.HostLan };

        public static void Add(List<ItemModel> tabs, UiText text, PlayMode selected)
        {
            foreach (var mode in s_modes)
            {
                tabs.Add(new ItemModel
                {
                    Id = mode.ToString(), Title = text.Get("ui.play-mode." + mode), IsSelected = mode == selected
                });
            }
        }

        public static PlayMode Read(string id)
        {
            return Enum.TryParse(id, out PlayMode mode) ? mode : PlayMode.Alone;
        }
    }
}
