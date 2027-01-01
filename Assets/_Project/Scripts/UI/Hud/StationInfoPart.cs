using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.UI.Flow;
using Novent.UI.Map;
using Novent.UI.Station;
using Novent.UI.Menu;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Novent.UI.Hud
{
    /// <summary>The station's three phases, today's remaining trips and Tally.</summary>
    public sealed class StationInfoPart : HudPart
    {
        [SerializeField] private ThemedText _day;
        [SerializeField] private ThemedText _tally;
        [SerializeField] private ThemedText _tripsLeft;
        [SerializeField] private RectTransform _needle;
        [SerializeField] private RectTransform[] _activeSlices;
        [SerializeField] private ThemedText _phaseBanner;

        [SerializeField] private Button _notebook;
        [SerializeField] private Button _storageButton;
        [SerializeField] private Button _map;
        [SerializeField] private Button _menu;

        private PanelService _panels;
        private ITripMap _tripMap;
        private IStory _story;
        private IDayCycle _cycle;
        private IStorage _storage;
        private UiSettings _preferences;
        private int _previousDay;
        private DayPhase _previousPhase;
        private float _fromAngle;
        private float _sweepLeft;
        private float _bannerLeft;
        private bool _needsRefresh;
        private Shown<int> _shownTally;

        protected override void OnBegin()
        {
            _cycle = Services.Get<IDayCycle>();
            _storage = Services.Get<IStorage>();
            Services.TryGet(out _preferences);
            _needsRefresh = true;
            _shownTally.Forget();
            Services.TryGet(out _panels);
            Services.TryGet(out _tripMap);
            Services.TryGet(out _story);
            Wire(_notebook, () => _panels.Open<NotebookPanel>());
            Wire(_storageButton, () => _panels.Open<StoragePanel>());
            Wire(_map, () => _panels.Open<WorldMapPanel>());
            Wire(_menu, () => _panels.Open<PausePanel>());
            // There is a map to show only once somebody has been outside.
            SetActive(_map, _tripMap?.Current != null);
        }

        private void Wire(Button button, UnityAction open)
        {
            if (button == null)
            {
                return;
            }
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                // Let go of it, or the next Space or Enter would press it again.
                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }
                if (_panels != null && _panels.Top == null)
                {
                    open();
                }
            });
        }

        protected override void OnEnd()
        {
            _bannerLeft = 0f;
            SetActive(_phaseBanner, false);
        }

        public override void Refresh(float deltaTime)
        {
            var day = _cycle.Day;
            var phase = _cycle.Phase;
            if (_needsRefresh || _previousDay != day || _previousPhase != phase)
            {
                ShowClock(day, phase);
            }
            if (_shownTally.Changes(_storage.Tally))
            {
                _tally.Set(Text.Tally(_storage.Tally));
            }
            // Between the first order and Linh, Tikko's drawing goes into the notebook.
            if (_notebook != null && _story != null && _panels != null && _panels.Top == null
                && _story.HasReached(GameIds.MilestoneFirstOrder) && !_story.HasReached(GameIds.MilestoneLinh))
            {
                TikkoDrawingFly.PlayOnce((RectTransform)_notebook.transform,
                    _preferences != null && _preferences.IsMotionReduced);
            }
            if (_needle != null)
            {
                _sweepLeft = Mathf.Max(0f, _sweepLeft - deltaTime);
                var angle = Mathf.Lerp(DayClock.NeedleAngle(phase), _fromAngle, _sweepLeft / DayClock.SweepSeconds);
                _needle.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            if (_bannerLeft > 0f)
            {
                _bannerLeft -= deltaTime;
                SetActive(_phaseBanner, _bannerLeft > 0f);
            }
        }

        private void ShowClock(int day, DayPhase phase)
        {
            var advances = DayClock.Advances(_previousDay, _previousPhase, day, phase);
            _fromAngle = DayClock.NeedleAngle(_previousPhase);
            _sweepLeft = advances && (_preferences == null || !_preferences.IsMotionReduced) ? DayClock.SweepSeconds : 0f;
            if (_phaseBanner != null && advances)
            {
                _phaseBanner.SetOrHide(Text.Get("ui.hud.phase." + phase));
                _bannerLeft = DayClock.BannerSeconds;
            }
            _previousDay = day;
            _previousPhase = phase;
            _needsRefresh = false;

            var hasClock = _needle != null;
            _day.Set(hasClock ? Text.Get("ui.hud.day", day)
                : Text.Get("ui.day-phase", day, Text.Get("daycycle.phase." + phase)));
            if (_tripsLeft != null)
            {
                _tripsLeft.Set(Text.Get("ui.hud.trips-left", DayClock.TripsLeft(phase)));
            }
            if (_activeSlices != null)
            {
                var active = DayClock.ActiveSlice(phase);
                for (var i = 0; i < _activeSlices.Length; i++)
                {
                    SetActive(_activeSlices[i], i == active);
                }
            }
        }
    }
}
