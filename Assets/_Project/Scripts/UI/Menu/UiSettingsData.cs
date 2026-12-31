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
        /// <summary>Legacy character choice, read only when characterId is missing.</summary>
        public bool isNiamh;
        public string characterId;

        /// <summary>Older files only: one volume from 0 to 10. Replaced by the five below.</summary>
        public int volume = UiSettings.OldMaxVolume;

        /// <summary>Percent; below 0 = never saved.</summary>
        public int masterVolume = -1;
        public int musicVolume = UiSettings.DefaultMusicVolume;
        public int effectsVolume = UiSettings.DefaultEffectsVolume;
        public int warningsVolume = UiSettings.DefaultWarningsVolume;
        public int voiceVolume = UiSettings.DefaultVoiceVolume;
    }
}
