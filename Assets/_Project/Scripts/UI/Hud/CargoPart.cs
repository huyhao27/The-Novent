using Novent.Core;
using Novent.Gameplay.Shared.Gear;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>Bag weight; the bar shows for a moment after a change and stays while the bag is full.</summary>
    public sealed class CargoPart : HudPart
    {
        [SerializeField] private ThemedText _weight;
        [SerializeField] private UiGauge _bar;
        [SerializeField] private ThemedText _state;

        private IGear _gear;
        private Shown<int> _used;
        private Shown<int> _capacity;
        private float _shownFor;

        protected override void OnBegin()
        {
            _gear = Services.Get<IGear>();
            _used.Forget();
            _capacity.Forget();
        }

        public override void Refresh(float deltaTime)
        {
            var cargo = _gear.Cargo;
            if (cargo == null || cargo.CapacityGrams <= 0)
            {
                return;
            }
            var ratio = cargo.UsedGrams / (float)cargo.CapacityGrams;
            var isFull = ratio >= 1f;
            // Not short-circuited: both values must be remembered.
            if (_used.Changes(cargo.UsedGrams) | _capacity.Changes(cargo.CapacityGrams))
            {
                _shownFor = Settings.CargoShownSeconds;
                _weight.Set(Text.Get("ui.hud.cargo", Text.Kilograms(cargo.UsedGrams), Text.Kilograms(cargo.CapacityGrams)));
                _bar.SetRatio(ratio);
                _bar.SetSkin(isFull ? "Cargo_Overload" : "Cargo_Fill", isFull ? ColorRole.Danger : ColorRole.Accent);
                _state.SetColor(isFull ? ColorRole.Danger : ColorRole.Warning);
                _state.SetOrHide(isFull ? Text.Get("ui.cargo.full")
                    : ratio >= Settings.CargoNearlyFullRatio ? Text.Get("ui.hud.cargo-nearly-full") : null);
            }
            _shownFor -= deltaTime;
            _bar.SetVisible(isFull || _shownFor > 0f);
        }
    }
}
