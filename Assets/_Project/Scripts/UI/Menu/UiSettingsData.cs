using System;

namespace Novent.UI.Menu
{
    [Serializable]
    public sealed class UiSettingsData
    {
        public int scaleIndex;
        public bool hasReducedMotion;
        public bool showsHints = true;
        public bool isNiamh;
        public int volume = UiSettings.MaxVolume;
    }
}
