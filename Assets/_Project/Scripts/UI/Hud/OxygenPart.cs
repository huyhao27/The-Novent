using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Player;
using Novent.UI.Menu;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>The Oxy column, its warnings, and the bottles that can still help.</summary>
    public sealed class OxygenPart : HudPart
    {
        private static readonly string[] s_fills =
        {
            "Oxygen_Fill_Enough", "Oxygen_Fill_Enough", "Oxygen_Fill_Low", "Oxygen_Fill_Danger"
        };

        private static readonly string[] s_frames =
        {
            "Oxygen_Frame_Enough", "Oxygen_Frame_Enough", "Oxygen_Frame_Low", "Oxygen_Frame_Danger"
        };

        private static readonly ColorRole[] s_colors =
        {
            ColorRole.Oxygen, ColorRole.Oxygen, ColorRole.Warning, ColorRole.Danger
        };

        [SerializeField] private UiGauge _gauge;
        [SerializeField] private ThemedImage _frame;
        [SerializeField] private ThemedText _number;
        [SerializeField] private ThemedText _warning;
        [SerializeField] private ThemedText _drain;
        [SerializeField] private ThemedText _bottles;

        [Tooltip("Corner brackets over the whole screen from the low level on.")]
        [SerializeField] private CanvasGroup _lowFrame;

        [Tooltip("Red border over the whole screen at the critical level.")]
        [SerializeField] private CanvasGroup _criticalFrame;

        private IFlyers _flyers;
        private IGear _gear;
        private UiSettings _preferences;
        private OxygenReader _reader;
        private Shown<int> _oxygen;
        private Shown<OxygenLevel> _level;
        private Shown<bool> _isFast;
        private Shown<(int Bottles, int Left, bool CanRefill)> _bottleState;

        protected override void OnBegin()
        {
            _flyers = Services.Get<IFlyers>();
            _gear = Services.Get<IGear>();
            Services.TryGet(out _preferences);
            _reader ??= new OxygenReader(Settings);
            _reader.Reset();
            _oxygen.Forget();
            _level.Forget();
            _isFast.Forget();
            _bottleState.Forget();
        }

        public override void Refresh(float deltaTime)
        {
            var flyer = _flyers.Local;
            if (flyer == null)
            {
                return;
            }
            _gauge.SetRatio(OxygenReader.RatioOf(flyer));
            var whole = Mathf.CeilToInt(flyer.Oxygen);
            if (_oxygen.Changes(whole))
            {
                _number.Set(Text.Get("ui.hud.oxygen", whole, Mathf.RoundToInt(flyer.MaxOxygen)));
            }
            var level = _reader.LevelOf(flyer);
            if (_level.Changes(level))
            {
                ShowLevel(level);
            }
            var isFast = _reader.IsDrainingFast(flyer);
            if (_isFast.Changes(isFast))
            {
                _drain.SetOrHide(isFast ? Text.Get("ui.hud.fast-drain") : null);
            }
            ShowBottles(flyer);
            Blink(level);
        }

        private void ShowLevel(OxygenLevel level)
        {
            var index = (int)level;
            _gauge.SetSkin(s_fills[index], s_colors[index]);
            _frame.SetSprite(s_frames[index]);
            _number.SetColor(level >= OxygenLevel.Low ? s_colors[index] : ColorRole.Text);
            _warning.SetColor(s_colors[index]);
            _warning.SetOrHide(level switch
            {
                OxygenLevel.Half => Text.Get("ui.hud.oxygen-half"),
                OxygenLevel.Low => Text.Get("ui.hud.oxygen-low"),
                OxygenLevel.Critical => Text.Get("ui.hud.oxygen-critical"),
                _ => null
            });
            SetActive(_lowFrame, level == OxygenLevel.Low);
            SetActive(_criticalFrame, level == OxygenLevel.Critical);
        }

        private void ShowBottles(IFlyer flyer)
        {
            var bottles = _gear.Cargo?.Bottles ?? 0;
            var refill = flyer.BottleRestoreLeft;
            if (!_bottleState.Changes((bottles, Mathf.FloorToInt(refill), refill > 0.5f)))
            {
                return;
            }
            _bottles.SetOrHide(bottles > 0
                ? Text.Get("ui.hud.oxygen-bottle-count", bottles) + "\n" + Text.Get(OxygenReader.BottleRefill(refill))
                : null);
        }

        private void Blink(OxygenLevel level)
        {
            if (level < OxygenLevel.Low)
            {
                return;
            }
            var isSteady = _preferences != null && (_preferences.IsFlickerReduced || _preferences.IsMotionReduced);
            var alpha = isSteady ? 1f : 0.65f + 0.35f * Mathf.Cos(Time.unscaledTime * Settings.WarningBlinkRate * 2f * Mathf.PI);
            (level == OxygenLevel.Low ? _lowFrame : _criticalFrame).alpha = alpha;
        }
    }
}
