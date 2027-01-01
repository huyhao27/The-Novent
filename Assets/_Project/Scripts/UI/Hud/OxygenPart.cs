using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Map;
using Novent.UI.Map;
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
            "Oxygen_Fill_Enough", "Oxygen_Fill_Low", "Oxygen_Fill_Low", "Oxygen_Fill_Danger"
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

        [Tooltip("The card with the sign and the words.")]
        [SerializeField] private CanvasGroup _warningTriangle;
        [SerializeField] private CanvasGroup _warningSign;
        [SerializeField] private CanvasGroup _warningFlash;
        [SerializeField] private RectTransform _distanceIcon;

        private IFlyers _flyers;
        private ITripMap _map;
        private PanelService _panels;
        private IGear _gear;
        private UiSettings _preferences;
        private OxygenReader _reader;
        private Shown<(int, int, int)> _oxygen;
        private Shown<OxygenLevel> _level;
        private Shown<(int?, string)> _distance;
        private Shown<(int Bottles, int Left, bool CanRefill)> _bottleState;

        internal float LastCrossing { get; set; }

        protected override void OnBegin()
        {
            _flyers = Services.Get<IFlyers>();
            _gear = Services.Get<IGear>();
            _map = Services.Get<ITripMap>();
            _panels = Services.Get<PanelService>();
            Services.TryGet(out _preferences);
            _reader ??= new OxygenReader(Settings);
            LastCrossing = float.NegativeInfinity;
            EventBus<OxygenWarningEvent>.Subscribe(HandleWarning);
            _oxygen.Forget();
            _level.Forget();
            _distance.Forget();
            _bottleState.Forget();
        }

        protected override void OnEnd()
        {
            EventBus<OxygenWarningEvent>.Unsubscribe(HandleWarning);
        }

        private void HandleWarning(OxygenWarningEvent warning)
        {
            var flyer = _flyers.Local;
            if (flyer != null && flyer.Owner == warning.Player)
            {
                LastCrossing = Time.unscaledTime;
            }
        }

        public override void Refresh(float deltaTime)
        {
            var flyer = _flyers.Local;
            if (flyer == null)
            {
                return;
            }
            if (_gauge != null)
            {
                _gauge.SetRatio(OxygenReader.RatioOf(flyer));
            }
            var whole = Mathf.CeilToInt(flyer.Oxygen);
            var capacity = Mathf.RoundToInt(flyer.MaxOxygen);
            var seconds = Mathf.CeilToInt(flyer.SuffocationSeconds);
            if (_oxygen.Changes((whole, capacity, seconds)))
            {
                _number.Set(seconds > 0 ? Text.Get("ui.hud.suffocation-clock", seconds)
                    : Text.Get("ui.hud.oxygen", whole, capacity));
            }
            var level = _reader.LevelOf(flyer);
            if (_level.Changes(level))
            {
                ShowLevel(level);
            }
            var isMapOpen = _panels.IsOpen<WorldMapPanel>();
            var metres = isMapOpen ? null : OxygenReader.DistanceToStation(_map.Current, flyer);
            var marks = isMapOpen ? "" : OxygenReader.DrainMarks(flyer);
            if (_distance.Changes((metres, marks)))
            {
                var distance = metres.HasValue ? Text.Get("ui.hud.station-distance", metres.Value) : "";
                var separator = metres.HasValue && marks.Length > 0 ? " " : "";
                if (_drain != null)
                {
                    _drain.SetOrHide(distance + separator + marks);
                }
                SetActive(_distanceIcon, metres.HasValue);
            }
            if (_bottles != null)
            {
                if (isMapOpen)
                {
                    SetActive(_bottles, false);
                    _bottleState.Forget();
                }
                else
                {
                    ShowBottles(flyer);
                }
            }
            Blink(level);
        }

        private void ShowLevel(OxygenLevel level)
        {
            var index = (int)level;
            // The map shows the number alone.
            if (_gauge != null)
            {
                _gauge.SetSkin(s_fills[index], s_colors[index]);
                _frame.SetSprite(s_frames[index]);
            }
            _number.SetColor(level == OxygenLevel.Critical ? ColorRole.Text : ColorRole.Oxygen);
            var warning = OxygenReader.WarningKey(level);
            _warning.SetOrHide(warning == null ? null : Text.Get(warning));
            SetActive(_warningTriangle, level != OxygenLevel.Fine);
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
            var isSteady = _preferences != null && (_preferences.IsFlickerReduced || _preferences.IsMotionReduced);
            var flash = OxygenReader.Flash(level, Time.unscaledTime - LastCrossing, isSteady);
            if (_warningFlash != null)
            {
                _warningFlash.alpha = flash;
            }
            if (_lowFrame != null)
            {
                // ui-nhip in ui/kieu.mjs of web 164: two steps in 0.66 s.
                _lowFrame.alpha = isSteady || Mathf.Repeat(Time.unscaledTime, 0.66f) < 0.33f ? 1f : 0.45f;
            }
            if (_criticalFrame != null)
            {
                _criticalFrame.alpha = isSteady ? 1f : Mathf.Max(0.5f, flash);
            }
            if (_warningTriangle != null)
            {
                _warningTriangle.alpha = 1f;
            }
            if (_warningSign != null)
            {
                _warningSign.alpha = level >= OxygenLevel.Low && !isSteady ? Mathf.Max(0.5f, flash) : 1f;
            }
        }
    }
}
