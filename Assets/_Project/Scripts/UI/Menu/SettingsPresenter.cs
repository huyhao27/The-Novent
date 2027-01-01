using System;
using System.Collections.Generic;
using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    /// <summary>Four pages of preferences. Every change applies and is saved at once.</summary>
    public sealed class SettingsPresenter : ScreenPresenter
    {
        private const string Picture = "picture";
        private const string Sound = "sound";
        private const string Controls = "controls";
        private const string Support = "support";

        private static readonly string[] s_pages = { Picture, Sound, Controls, Support };
        private static readonly bool[] s_offOn = { false, true };
        private static readonly PictureQuality[] s_qualities =
        {
            PictureQuality.Light, PictureQuality.Balanced, PictureQuality.Best
        };

        private readonly UiSettings _settings;
        private readonly Dictionary<string, SettingRow[]> _rows;
        private readonly ItemPicker _picker = new();
        private int _page;

        /// <param name="setFullScreen">The window may follow a frame later; refresh the screen then.</param>
        public SettingsPresenter(
            UiText text, IScreenHost host, UiSettings settings, Func<bool> isFullScreen, Action<bool> setFullScreen)
            : base(text, host)
        {
            _settings = settings;
            var defaults = new UiSettings(new UiSettingsData(), _ => { });
            _rows = new Dictionary<string, SettingRow[]>
            {
                [Picture] = new[]
                {
                    Switch("full-screen", isFullScreen, setFullScreen, true),
                    Range("brightness", () => _settings.BrightnessPercent, v => _settings.BrightnessPercent = v,
                        UiSettings.BrightnessStep, defaults.BrightnessPercent),
                    Choice("quality", s_qualities, () => _settings.Quality, v => _settings.Quality = v,
                        v => Text.Get("ui.quality." + v), defaults.Quality),
                    Choice("scale", UiSettings.Scales, () => _settings.ScalePercent, v => _settings.ScalePercent = v,
                        v => Text.Get("ui.percent", v), defaults.ScalePercent)
                },
                [Sound] = new[]
                {
                    Volume("volume", () => _settings.MasterVolume, v => _settings.MasterVolume = v, defaults.MasterVolume),
                    Volume("music", () => _settings.MusicVolume, v => _settings.MusicVolume = v, defaults.MusicVolume),
                    Volume("effects", () => _settings.EffectsVolume, v => _settings.EffectsVolume = v, defaults.EffectsVolume),
                    Volume("warnings", () => _settings.WarningsVolume, v => _settings.WarningsVolume = v, defaults.WarningsVolume),
                    Volume("voice", () => _settings.VoiceVolume, v => _settings.VoiceVolume = v, defaults.VoiceVolume)
                },
                [Controls] = new[]
                {
                    Choice("hold", s_offOn, () => _settings.IsTapToHold, v => _settings.IsTapToHold = v,
                        v => Text.Get(v ? "ui.settings.tap" : "ui.settings.by-hand"), defaults.IsTapToHold)
                },
                [Support] = new[]
                {
                    Switch("hints", () => _settings.ShowsHints, v => _settings.ShowsHints = v, defaults.ShowsHints),
                    Switch("motion", () => _settings.IsMotionReduced, v => _settings.IsMotionReduced = v, defaults.IsMotionReduced),
                    Switch("flicker", () => _settings.IsFlickerReduced, v => _settings.IsFlickerReduced = v, defaults.IsFlickerReduced)
                }
            };
        }

        private SettingRow[] Rows => _rows[s_pages[_page]];

        internal bool IsSoundPage => s_pages[_page] == Sound;

        private SettingRow Selected => Array.Find(Rows, row => row.Id == _picker.Id) ?? Rows[0];

        public override void Reset()
        {
            ShowPage(0);
        }

        public override void SelectTab(string id)
        {
            ShowPage(Array.IndexOf(s_pages, id));
        }

        /// <summary>Goes to the page before (-1) or after (+1), around the ends.</summary>
        public void TurnPage(int delta)
        {
            ShowPage((_page + delta + s_pages.Length) % s_pages.Length);
        }

        public override void Select(string id)
        {
            _picker.Select(id);
        }

        public override void Activate(string id)
        {
            // Clicking a scale only selects it: going on from its end is nobody's intention.
            if (!Selected.IsRange)
            {
                Selected.Step(1);
            }
        }

        public override void Step(int delta)
        {
            Selected.Step(delta);
        }

        public void ResetSelected()
        {
            Selected.Reset();
        }

        public override ScreenModel Build()
        {
            var model = new ScreenModel { Title = Text.Get("ui.settings.title") };
            for (var i = 0; i < s_pages.Length; i++)
            {
                model.Tabs.Add(new ItemModel
                {
                    Id = s_pages[i], Title = Text.Get("ui.settings.page." + s_pages[i]), IsSelected = i == _page
                });
            }
            foreach (var row in Rows)
            {
                model.Items.Add(new ItemModel { Id = row.Id, Title = Text.Get("ui.settings." + row.Id), Value = row.Value() });
            }
            var selected = _picker.Mark(model.Items);
            model.DetailBody = Text.Get("ui.settings." + selected.Id + ".about");
            if (s_pages[_page] == Controls)
            {
                KeyLines.Add(model.Lines, Text);
            }
            model.Extra = new ActionModel { Text = Text.Get("ui.settings.reset"), Pressed = ResetSelected };
            return model;
        }

        private static T Next<T>(IReadOnlyList<T> values, T current, int delta)
        {
            var index = 0;
            for (var i = 0; i < values.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(values[i], current))
                {
                    index = i;
                }
            }
            return values[(index + delta + values.Count) % values.Count];
        }

        private void ShowPage(int page)
        {
            _page = page;
            _picker.Clear();
        }

        private SettingRow Switch(string id, Func<bool> get, Action<bool> set, bool initial)
        {
            return Choice(id, s_offOn, get, set, v => Text.Get(v ? "ui.on" : "ui.off"), initial);
        }

        private static SettingRow Choice<T>(
            string id, IReadOnlyList<T> values, Func<T> get, Action<T> set, Func<T, string> write, T initial)
        {
            return new SettingRow
            {
                Id = id,
                Value = () => write(get()),
                Step = delta => set(Next(values, get(), delta)),
                Reset = () => set(initial)
            };
        }

        private SettingRow Volume(string id, Func<int> get, Action<int> set, int initial)
        {
            return Range(id, get, set, UiSettings.VolumeStep, initial);
        }

        // The setting itself stops at its ends.
        private SettingRow Range(string id, Func<int> get, Action<int> set, int step, int initial)
        {
            return new SettingRow
            {
                Id = id,
                IsRange = true,
                Value = () => Text.Get("ui.percent", get()),
                Step = delta => set(get() + delta * step),
                Reset = () => set(initial)
            };
        }
    }
}
