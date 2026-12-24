using System;
using Novent.Core.Save;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.UI.Menu
{
    /// <summary>This machine's preferences. Kept apart from the world save.</summary>
    public sealed class UiSettings : ICharacterChoice
    {
        public const string SectionKey = "ui";

        private static readonly float[] s_scales = { 1f, 1.25f };

        private readonly SaveService _save;
        private readonly UiSettingsData _data;

        public UiSettings(SaveService save)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _data = _save.TryGet(SectionKey, out UiSettingsData data) ? data : new UiSettingsData();
            // The file can be edited or come from an older build.
            _data.scaleIndex = Math.Clamp(_data.scaleIndex, 0, s_scales.Length - 1);
            _data.volume = Math.Clamp(_data.volume, 0, MaxVolume);
        }

        public const int MaxVolume = 10;

        public event Action Changed;

        public float Scale => s_scales[_data.scaleIndex];

        public bool IsLargestScale => _data.scaleIndex == s_scales.Length - 1;

        public bool HasReducedMotion => _data.hasReducedMotion;

        public bool ShowsHints => _data.showsHints;

        /// <summary>Look only; both characters play the same.</summary>
        public bool IsNiamh => _data.isNiamh;

        public string LocalCharacterId => IsNiamh ? VisualIds.CharacterNiamh : VisualIds.CharacterViet;

        public string OtherCharacterId => IsNiamh ? VisualIds.CharacterViet : VisualIds.CharacterNiamh;

        /// <summary>0–10.</summary>
        public int Volume => _data.volume;

        public void StepScale(int delta)
        {
            _data.scaleIndex = Math.Clamp(_data.scaleIndex + delta, 0, s_scales.Length - 1);
            Store();
        }

        public void ToggleReducedMotion()
        {
            _data.hasReducedMotion = !_data.hasReducedMotion;
            Store();
        }

        public void ToggleHints()
        {
            _data.showsHints = !_data.showsHints;
            Store();
        }

        public void ToggleCharacter()
        {
            _data.isNiamh = !_data.isNiamh;
            Store();
        }

        public void StepVolume(int delta)
        {
            _data.volume = Math.Clamp(_data.volume + delta, 0, MaxVolume);
            Store();
        }

        private void Store()
        {
            _save.Set(SectionKey, _data);
            _save.Save();
            Changed?.Invoke();
        }
    }
}
