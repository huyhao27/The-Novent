using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    /// <summary>One row per preference; click toggles, minus and plus step the selected one.</summary>
    public sealed class SettingsPresenter : ScreenPresenter
    {
        private const string Scale = "scale";
        private const string Volume = "volume";
        private const string Motion = "motion";
        private const string Hints = "hints";
        private const string Character = "character";

        private readonly UiSettings _settings;
        private readonly ItemPicker _picker = new();

        public SettingsPresenter(UiText text, IScreenHost host, UiSettings settings)
            : base(text, host)
        {
            _settings = settings;
        }

        public override void Select(string id)
        {
            _picker.Select(id);
        }

        public override void Activate(string id)
        {
            switch (id)
            {
                case Motion:
                    _settings.ToggleReducedMotion();
                    break;
                case Hints:
                    _settings.ToggleHints();
                    break;
                case Character:
                    _settings.ToggleCharacter();
                    break;
            }
        }

        public override void Step(int delta)
        {
            if (_picker.Id == Scale)
            {
                _settings.StepScale(delta);
            }
            else if (_picker.Id == Volume)
            {
                _settings.StepVolume(delta);
            }
        }

        public override ScreenModel Build()
        {
            var model = new ScreenModel { Title = Text.Get("ui.settings.title") };
            var percent = Text.Get("ui.percent", Text.Number(_settings.Scale * 100f));
            var volume = Text.Get("ui.percent", _settings.Volume * 100 / UiSettings.MaxVolume);
            Add(model, Scale, percent);
            Add(model, Volume, volume);
            Add(model, Motion, OnOff(_settings.HasReducedMotion));
            Add(model, Hints, OnOff(_settings.ShowsHints));
            Add(model, Character, Text.Get(_settings.IsNiamh ? "ui.settings.niamh" : "ui.settings.viet"));
            var selected = _picker.Mark(model.Items);
            if (selected.Id == Scale)
            {
                model.Stepper = Stepper(percent, _settings.Scale > 1f, !_settings.IsLargestScale);
            }
            else if (selected.Id == Volume)
            {
                model.Stepper = Stepper(volume, _settings.Volume > 0, _settings.Volume < UiSettings.MaxVolume);
            }
            model.Primary = new ActionModel { Text = Text.Get("ui.back"), Pressed = Host.Close };
            return model;
        }

        private static StepperModel Stepper(string value, bool canDecrease, bool canIncrease)
        {
            return new StepperModel { Value = value, CanDecrease = canDecrease, CanIncrease = canIncrease };
        }

        private void Add(ScreenModel model, string id, string value)
        {
            model.Items.Add(new ItemModel { Id = id, Title = Text.Get("ui.settings." + id), Value = value });
        }

        private string OnOff(bool isOn)
        {
            return Text.Get(isOn ? "ui.on" : "ui.off");
        }
    }
}
