using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.UI.Screens;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>"Afternoon → Evening" across the screen for a second after skipping part of the day. Takes every key.</summary>
    public sealed class PhaseBannerPanel : Panel
    {
        private const float Seconds = 1f;

        [SerializeField] private ThemedText _line;

        private UiText _text;
        private float _left;

        /// <summary>Call before the panel opens.</summary>
        public void Show(DayPhase from, DayPhase to)
        {
            _text ??= new UiText(Services.Get<IGameText>());
            _line.Set(to switch
            {
                DayPhase.Afternoon => _text.Get("ui.phase.Midday"),
                DayPhase.Evening => _text.Get("ui.phase.Evening"),
                _ => _text.Get("ui.phase-banner", _text.Get("daycycle.phase." + from), _text.Get("daycycle.phase." + to))
            });
        }

        protected override void OnOpened()
        {
            _left = Seconds;
        }

        protected override bool OnBack()
        {
            return true;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }
            _left -= Time.unscaledDeltaTime;
            if (_left <= 0f)
            {
                Panels.Close(this);
            }
        }
    }
}
