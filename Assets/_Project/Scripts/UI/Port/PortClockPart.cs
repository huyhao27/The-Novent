using Novent.Gameplay.Shared.Trade;
using Novent.UI.Hud;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Port
{
    /// <summary>Time left, and that no more ships will come.</summary>
    public sealed class PortClockPart : PortPart
    {
        [SerializeField] private ThemedText _time;
        [SerializeField] private ThemedText _closed;

        private Shown<int> _seconds;

        protected override void OnBegin()
        {
            base.OnBegin();
            _seconds.Forget();
        }

        protected override void Animate(ITradeSession session, float deltaTime)
        {
            var left = SecondsLeft(session.Duration, session.DisplayTime);
            if (_seconds.Changes(left))
            {
                _time.Set(Text.Get("ui.port.time", Text.ClockMinutes(left), Text.ClockSeconds(left)));
                _time.SetColor(left <= Settings.TradeLastSeconds ? ColorRole.Danger : ColorRole.Text);
            }
        }

        public static int SecondsLeft(float duration, float time)
        {
            return Mathf.Max(0, Mathf.CeilToInt(duration - time));
        }

        protected override void Rebuild(ITradeSession session)
        {
            var isClosed = session.IsArrivalClosed && session.Stage != TradeStage.Tutorial;
            _closed.SetOrHide(isClosed ? Text.Get("ui.port.closed") : null);
        }
    }
}
