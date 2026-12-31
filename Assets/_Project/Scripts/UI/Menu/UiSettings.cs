using System;
using System.Collections.Generic;
using Novent.Core.Save;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.UI.Menu
{
    /// <summary>This machine's preferences, saved on every change. Kept apart from the world save.</summary>
    public sealed class UiSettings : ICharacterChoice, IViewComfort, IHoldMode, IAudioLevels
    {
        public const string SectionKey = "ui";
        public const int MaxVolume = 100;
        public const int VolumeStep = 10;
        public const int DefaultMasterVolume = 80;
        public const int DefaultMusicVolume = 70;
        public const int DefaultEffectsVolume = 80;
        public const int DefaultWarningsVolume = 90;
        public const int DefaultVoiceVolume = 100;
        public const int OldMaxVolume = 10;
        public const int MinBrightness = 40;
        public const int MaxBrightness = 100;
        public const int BrightnessStep = 10;

        /// <summary>The scene exactly as drawn.</summary>
        public const int NormalBrightness = 60;
        public const int NormalScale = 100;

        private const int OldLargeScale = 125;
        private const float MinimumTextSize = 20f;

        private static readonly int[] s_scales = { 90, NormalScale, 110, OldLargeScale };
        private static readonly float[] s_dustShares = { 0.4f, 1f, 1.6f };

        private readonly UiSettingsData _data;
        private readonly Action<UiSettingsData> _store;

        public UiSettings(SaveService save)
            : this(Load(save), data => Write(save, data))
        {
        }

        /// <param name="store">Called with the data after every change.</param>
        public UiSettings(UiSettingsData data, Action<UiSettingsData> store)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            Repair(_data);
        }

        public event Action Changed;

        public static IReadOnlyList<int> Scales => s_scales;

        public float Scale => _data.scalePercent / 100f;

        public float TextSize(float normalSize)
        {
            if (ScalePercent == NormalScale)
            {
                return normalSize;
            }
            return Math.Max(MinimumTextSize, MathF.Round(normalSize * Scale, MidpointRounding.AwayFromZero));
        }

        /// <summary>One of Scales.</summary>
        public int ScalePercent
        {
            get => _data.scalePercent;
            set => Change(ref _data.scalePercent, Nearest(s_scales, value));
        }

        /// <summary>40–100 in steps of 10; 60 is the scene as drawn.</summary>
        public int BrightnessPercent
        {
            get => _data.brightnessPercent;
            set => Change(ref _data.brightnessPercent, ToBrightness(value));
        }

        public PictureQuality Quality
        {
            get => _data.quality;
            set => Change(ref _data.quality, value);
        }

        /// <summary>0–100 in steps of 10, like the four below. Everything goes through this one.</summary>
        public int MasterVolume
        {
            get => _data.masterVolume;
            set => Change(ref _data.masterVolume, ToVolume(value));
        }

        public int MusicVolume
        {
            get => _data.musicVolume;
            set => Change(ref _data.musicVolume, ToVolume(value));
        }

        public int EffectsVolume
        {
            get => _data.effectsVolume;
            set => Change(ref _data.effectsVolume, ToVolume(value));
        }

        public int WarningsVolume
        {
            get => _data.warningsVolume;
            set => Change(ref _data.warningsVolume, ToVolume(value));
        }

        public int VoiceVolume
        {
            get => _data.voiceVolume;
            set => Change(ref _data.voiceVolume, ToVolume(value));
        }

        public bool IsTapToHold
        {
            get => _data.isTapToHold;
            set => Change(ref _data.isTapToHold, value);
        }

        public bool ShowsHints
        {
            get => _data.showsHints;
            set => Change(ref _data.showsHints, value);
        }

        public bool IsMotionReduced
        {
            get => _data.hasReducedMotion;
            set => Change(ref _data.hasReducedMotion, value);
        }

        public bool IsFlickerReduced
        {
            get => _data.hasReducedFlicker;
            set => Change(ref _data.hasReducedFlicker, value);
        }

        /// <summary>Look only; both characters play the same.</summary>
        public bool IsNiamh
        {
            get => _data.isNiamh;
            set => Change(ref _data.isNiamh, value);
        }

        public float Brightness => _data.brightnessPercent / (float)NormalBrightness;

        public float DustShare => s_dustShares[(int)_data.quality];

        public bool HasLights => _data.quality != PictureQuality.Light;

        public string LocalCharacterId => IsNiamh ? VisualIds.CharacterNiamh : VisualIds.CharacterViet;

        public string OtherCharacterId => IsNiamh ? VisualIds.CharacterViet : VisualIds.CharacterNiamh;

        private static UiSettingsData Load(SaveService save)
        {
            if (save == null)
            {
                throw new ArgumentNullException(nameof(save));
            }
            return save.TryGet(SectionKey, out UiSettingsData data) ? data : new UiSettingsData();
        }

        private static void Write(SaveService save, UiSettingsData data)
        {
            save.Set(SectionKey, data);
            save.Save();
        }

        // The file can be edited or come from an older build.
        private static void Repair(UiSettingsData data)
        {
            if (data.scalePercent == 0)
            {
                data.scalePercent = data.scaleIndex > 0 ? OldLargeScale : NormalScale;
            }
            data.scalePercent = Nearest(s_scales, data.scalePercent);
            data.brightnessPercent = ToBrightness(data.brightnessPercent);
            data.quality = (PictureQuality)Math.Clamp((int)data.quality, 0, s_dustShares.Length - 1);
            if (data.masterVolume < 0)
            {
                // Full volume was the old default, so it says nothing about what the player wants.
                data.masterVolume = data.volume >= OldMaxVolume ? DefaultMasterVolume : data.volume * VolumeStep;
            }
            data.masterVolume = ToVolume(data.masterVolume);
            data.musicVolume = ToVolume(data.musicVolume);
            data.effectsVolume = ToVolume(data.effectsVolume);
            data.warningsVolume = ToVolume(data.warningsVolume);
            data.voiceVolume = ToVolume(data.voiceVolume);
        }

        private static int ToBrightness(int value)
        {
            return Math.Clamp(value, MinBrightness, MaxBrightness) / BrightnessStep * BrightnessStep;
        }

        private static int ToVolume(int value)
        {
            return Math.Clamp(value, 0, MaxVolume) / VolumeStep * VolumeStep;
        }

        private static int Nearest(int[] values, int value)
        {
            var best = values[0];
            foreach (var candidate in values)
            {
                if (Math.Abs(candidate - (long)value) < Math.Abs(best - (long)value))
                {
                    best = candidate;
                }
            }
            return best;
        }

        private void Change<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return;
            }
            field = value;
            _store(_data);
            Changed?.Invoke();
        }
    }
}
