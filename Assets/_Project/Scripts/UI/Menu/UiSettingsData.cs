using System;

namespace Novent.UI.Menu
{
    /// <summary>Preferences as saved. The initial values are the defaults, also for files from before a field existed.</summary>
    [Serializable]
    public sealed class UiSettingsData
    {
        /// <summary>Older files only: 0 = 100 %, 1 = 125 %. Replaced by scalePercent.</summary>
        public int scaleIndex;

        /// <summary>0 = never saved.</summary>
        public int scalePercent;
        public int brightnessPercent = UiSettings.NormalBrightness;
        public PictureQuality quality = PictureQuality.Balanced;
        public bool isTapToHold;
        public bool hasReducedMotion;
        public bool hasReducedFlicker;
        public bool showsHints = true;
        public bool isNiamh;
        public int volume = UiSettings.MaxVolume;
    }
}
