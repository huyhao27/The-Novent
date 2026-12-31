using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Menu;
using Novent.UI.Screens;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Hud
{
    /// <summary>
    /// Going to bed: the screen goes dark, "Day 3" turns into "Day 4" and says whether the game was
    /// saved. Takes every key meanwhile, so one night is never slept twice.
    /// </summary>
    public sealed class DayCardPanel : Panel
    {
        [SerializeField] private CanvasGroup _night;
        [SerializeField] private ThemedText _day;
        [SerializeField] private ThemedText _saved;
        [SerializeField] private ThemedText _goOn;
        [Tooltip("Covers the screen; any click or Submit goes on.")]
        [SerializeField] private Button _anywhere;

        private readonly DayChange _change = new();
        private Shown<int> _number;
        private UiText _text;
        private IDayCycle _cycle;
        private IVipTrade _vip;
        private UiSettings _settings;
        private int _fromDay;
        private long _savedBefore;
        private bool _hasAsked;
        private bool _hasReported;

        private void Awake()
        {
            _anywhere.onClick.AddListener(_change.Press);
        }

        /// <summary>Call before the panel opens: this player goes to bed.</summary>
        public void Sleep()
        {
            Prepare();
            _fromDay = _cycle.Day;
            _savedBefore = LastSave();
            _change.Begin();
        }

        /// <summary>Call before the panel opens: the crew slept already and this player has not seen it.</summary>
        public void ShowDay(int day)
        {
            Prepare();
            _fromDay = day - 1;
            // Whoever sent the crew to bed was told about the save.
            _hasReported = true;
            _change.Begin(true);
        }

        protected override void OnOpened()
        {
            Draw();
            EventBus<SleepStartedEvent>.Publish(new SleepStartedEvent());
        }

        protected override bool OnBack()
        {
            _change.Press();
            return true;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }
            var wasClearing = _change.IsClearing;
            _change.Tick(Time.unscaledDeltaTime);
            if (_change.IsAsking)
            {
                AskForTheDay();
            }
            if (!_hasReported && _change.Turn >= 1f)
            {
                ReportSave();
            }
            Draw();
            if (_change.IsClearing && !wasClearing)
            {
                EventBus<SleepEndedEvent>.Publish(new SleepEndedEvent());
            }
            if (_change.IsDone)
            {
                Panels.Close(this);
            }
        }

        private void Prepare()
        {
            _text ??= new UiText(Services.Get<IGameText>());
            _cycle = Services.Get<IDayCycle>();
            Services.TryGet(out _vip);
            Services.TryGet(out _settings);
            _hasAsked = _hasReported = false;
            _saved.Set(string.Empty);
            _goOn.Set(string.Empty);
            _number.Forget();
        }

        private void AskForTheDay()
        {
            if (!_hasAsked)
            {
                _hasAsked = true;
                Services.Get<IRequestChannel>().Send(new SleepRequest());
            }
            if (_cycle.Day == _fromDay && _vip?.PendingSceneId != null)
            {
                EventBus<SleepEndedEvent>.Publish(new SleepEndedEvent());
                Panels.Close(this);
                return;
            }
            if (_cycle.Day > _fromDay)
            {
                _change.Confirm();
            }
        }

        // The game saves a little after the day has changed, so this waits until the number has turned.
        private void ReportSave()
        {
            _hasReported = true;
            if (!Services.TryGet(out IWorldLibrary worlds) || worlds.Current == null
                || !Services.TryGet(out INetSession session) || !session.IsHost)
            {
                return;
            }
            var isSaved = LastSave() > _savedBefore;
            _saved.Set(_text.Get(isSaved ? "ui.day-card.saved" : "ui.day-card.not-saved"));
            if (!isSaved)
            {
                _goOn.Set(_text.Get("ui.day-card.go-on"));
                _change.WaitForPress();
            }
        }

        // From the list on disk: the open world counts itself as saved before the file is written.
        private static long LastSave()
        {
            if (!Services.TryGet(out IWorldLibrary worlds) || worlds.Current == null)
            {
                return 0;
            }
            foreach (var world in worlds.List())
            {
                if (world.Slot == worlds.Current.Slot)
                {
                    return world.LastSavedUtcTicks;
                }
            }
            return 0;
        }

        private void Draw()
        {
            _night.alpha = _change.Darkness;
            var isStill = _settings != null && _settings.IsMotionReduced;
            var number = _change.Turn >= 0.5f || (isStill && _change.Turn > 0f) ? _fromDay + 1 : _fromDay;
            if (_number.Changes(number))
            {
                _day.Set(_text.Get("ui.day-card.day", number));
            }
            // Edge on in the middle of the turn, like a card of a flip clock.
            _day.transform.localScale = new Vector3(1f, isStill ? 1f : Mathf.Abs(1f - 2f * _change.Turn), 1f);
        }
    }
}
