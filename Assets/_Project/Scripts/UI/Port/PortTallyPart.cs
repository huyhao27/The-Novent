using Novent.Gameplay.Shared.Trade;
using Novent.UI.Hud;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Port
{
    /// <summary>Tally and reputation of this session; what was just earned takes the place of the waiting ships.</summary>
    public sealed class PortTallyPart : PortPart
    {
        [SerializeField] private ThemedText _tally;
        [SerializeField] private ThemedText _reputation;
        [SerializeField] private ThemedText _gain;
        [SerializeField] private ThemedText _waiting;

        private Shown<int> _shownTally;
        private Shown<int> _shownReputation;
        private Shown<int> _shownWaiting;
        private float _gainLeft;

        protected override void OnBegin()
        {
            base.OnBegin();
            _shownReputation.Forget();
            _shownWaiting.Forget();
            // The first value of a session is not a gain.
            _shownTally.Changes(int.MaxValue);
            _gainLeft = 0f;
        }

        protected override void Animate(ITradeSession session, float deltaTime)
        {
            var before = _shownTally.Value;
            var tally = session.Stats.Tally;
            if (_shownTally.Changes(tally))
            {
                _tally.Set(Text.Tally(tally));
                if (tally > before)
                {
                    _gain.Set(Text.Get("ui.port.gain", tally - before));
                    _gainLeft = Settings.TallyGainSeconds;
                }
            }
            // A broken port's sessions count for nothing here (G84).
            SetActive(_reputation, session.Stage is not (TradeStage.Tutorial or TradeStage.Temporary));
            if (_shownReputation.Changes(session.Stats.ReputationChange))
            {
                var change = session.Stats.ReputationChange;
                _reputation.Set(Text.Get("ui.port.reputation", change > 0 ? "+" + change : change.ToString()));
            }
            if (_shownWaiting.Changes(session.Queue.Count))
            {
                _waiting.Set(Text.Get("ui.port.waiting", session.Queue.Count));
            }
            _gainLeft -= deltaTime;
            SetActive(_gain, _gainLeft > 0f);
            SetActive(_waiting, _gainLeft <= 0f && session.Queue.Count > 0);
        }
    }
}
