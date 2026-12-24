using Novent.Core;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Storage;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>Day, phase and Tally.</summary>
    public sealed class StationInfoPart : HudPart
    {
        [SerializeField] private ThemedText _day;
        [SerializeField] private ThemedText _tally;

        private IDayCycle _cycle;
        private IStorage _storage;
        private Shown<int> _shownDay;
        private Shown<DayPhase> _shownPhase;
        private Shown<int> _shownTally;

        protected override void OnBegin()
        {
            _cycle = Services.Get<IDayCycle>();
            _storage = Services.Get<IStorage>();
            _shownDay.Forget();
            _shownPhase.Forget();
            _shownTally.Forget();
        }

        public override void Refresh(float deltaTime)
        {
            // Not short-circuited: both values must be remembered.
            if (_shownDay.Changes(_cycle.Day) | _shownPhase.Changes(_cycle.Phase))
            {
                _day.Set(Text.Get("ui.day-phase", _cycle.Day, Text.Get("daycycle.phase." + _cycle.Phase)));
            }
            if (_shownTally.Changes(_storage.Tally))
            {
                _tally.Set(Text.Tally(_storage.Tally));
            }
        }
    }
}
