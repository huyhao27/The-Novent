using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.UI.Screens;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>"Day 3" for a moment after a night's sleep. Never blocks the controls.</summary>
    public sealed class DayCardPanel : Panel
    {
        private const float FadeShare = 0.25f;

        [SerializeField] private HudConfig _config;
        [SerializeField] private CanvasGroup _card;
        [SerializeField] private ThemedText _day;
        [SerializeField] private ThemedText _phase;

        private UiText _text;
        private float _seconds;
        private float _left;

        /// <summary>Call before the panel opens.</summary>
        public void ShowDay(int day)
        {
            _text ??= new UiText(Services.Get<IGameText>());
            _day.Set(_text.Get("ui.day-card.day", day));
            _phase.Set(_text.Get("daycycle.phase." + Services.Get<IDayCycle>().Phase));
        }

        protected override void OnOpened()
        {
            _seconds = Mathf.Max(0.1f, HudConfig.Of(_config).DayCardSeconds);
            _left = _seconds;
            _card.alpha = 1f;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }
            _left -= Time.unscaledDeltaTime;
            _card.alpha = Mathf.Clamp01(_left / (_seconds * FadeShare));
            if (_left <= 0f)
            {
                Panels.Close(this);
            }
        }
    }
}
