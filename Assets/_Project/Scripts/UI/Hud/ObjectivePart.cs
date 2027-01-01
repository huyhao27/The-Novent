using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Story;
using Novent.UI.Theme;
using Novent.UI.Menu;
using Novent.UI.Screens;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Novent.UI.Hud
{
    /// <summary>The objective, and in the station what to do about it right now.</summary>
    public sealed class ObjectivePart : HudPart
    {
        [SerializeField] private RectTransform _card;
        [SerializeField] private ThemedText _objective;

        [Tooltip("Optional: today's advice from IStationGuide.")]
        [SerializeField] private ThemedText _hint;

        [Tooltip("On in the station. Off outside, where the card folds away after a few seconds.")]
        [SerializeField] private bool _staysOpen;

        [Header("Station card (web 164, GD-205); empty outside.")]
        [SerializeField] private Button _button;
        [SerializeField] private Image _picture;
        [SerializeField] private UiItemList _needs;
        [SerializeField] private ThemedText _how;
        [SerializeField] private UiTheme _theme;

        private const float PopSeconds = 0.45f;
        private const float PopSize = 0.12f;

        private readonly List<ItemModel> _rows = new();
        private UiSettings _preferences;
        private bool _isOpen;
        private float _popLeft;
        // Kept while the panel is closed, so coming back with a new task still pops.
        private string _lastTask;

        private IStory _story;
        private IStationGuide _guide;
        private ICreatures _creatures;
        private Shown<int> _shownFight;
        private Shown<string> _shownObjective;
        private Shown<string> _shownHint;
        private bool _isDirty;
        private float _left;

        protected override void OnBegin()
        {
            _story = Services.Get<IStory>();
            Services.TryGet(out _guide);
            Services.TryGet(out _creatures);
            _shownFight.Forget();
            Services.TryGet(out _preferences);
            _isOpen = false;
            _popLeft = 0f;
            if (_button != null)
            {
                _card.localScale = Vector3.one;
                _button.onClick.RemoveAllListeners();
                _button.onClick.AddListener(Toggle);
            }
            _shownObjective.Forget();
            _shownHint.Forget();
            _isDirty = true;
            EventBus<StoryChangedEvent>.Subscribe(HandleStory);
            EventBus<StorageChangedEvent>.Subscribe(HandleStorage);
            EventBus<LootCollectedEvent>.Subscribe(HandleLoot);
            EventBus<DayPhaseChangedEvent>.Subscribe(HandlePhase);
            EventBus<RoomRepairedEvent>.Subscribe(HandleRoom);
        }

        protected override void OnEnd()
        {
            EventBus<StoryChangedEvent>.Unsubscribe(HandleStory);
            EventBus<StorageChangedEvent>.Unsubscribe(HandleStorage);
            EventBus<LootCollectedEvent>.Unsubscribe(HandleLoot);
            EventBus<DayPhaseChangedEvent>.Unsubscribe(HandlePhase);
            EventBus<RoomRepairedEvent>.Unsubscribe(HandleRoom);
        }

        /// <summary>What to do right now in the boss fight. Bosses have no health bar (D-EXP-30).</summary>
        public static TextRef FightLine(IBoss boss)
        {
            if (boss == null || !boss.IsFighting)
            {
                return default;
            }
            return boss.Phase == 1 ? new TextRef("ui.hud.boss-anchors", boss.AnchorsLeft) : new TextRef("ui.hud.boss-loose");
        }

        public override void Refresh(float deltaTime)
        {
            var boss = _creatures?.Boss;
            var isFighting = boss != null && boss.IsFighting;
            if (_shownFight.Changes(!isFighting ? -1 : boss.Phase == 1 ? boss.AnchorsLeft : 0))
            {
                _isDirty = true;
            }
            if (_isDirty)
            {
                _isDirty = false;
                Rewrite();
            }
            _left -= deltaTime;
            SetActive(_card, _staysOpen || isFighting || _left > 0f);
            if (_popLeft > 0f)
            {
                _popLeft = Mathf.Max(0f, _popLeft - deltaTime);
                var grow = Mathf.Sin(Mathf.PI * (1f - _popLeft / PopSeconds));
                _card.localScale = Vector3.one * (1f + PopSize * grow);
            }
        }

        private void Rewrite()
        {
            var fight = FightLine(_creatures?.Boss);
            var task = fight.IsEmpty ? _story.Objective : fight;
            var objective = task.IsEmpty ? null : Text.Get("ui.hud.goal", task);
            if (_shownObjective.Changes(objective))
            {
                _isOpen = false;
                // A new thing to do pops once and sounds; opening the station is not news.
                if (_lastTask != null && objective != null && objective != _lastTask && _button != null)
                {
                    UiSounds.Cue(UiCue.HintShown);
                    _popLeft = _preferences == null || !_preferences.IsMotionReduced ? PopSeconds : 0f;
                }
                _lastTask = objective ?? _lastTask;
                _objective.Set(objective);
                _left = Settings.ObjectiveSeconds;
            }
            ShowCard();
            if (_hint == null || _guide == null)
            {
                return;
            }
            var hint = Text.Get(_guide.Hint.Text);
            if (_shownHint.Changes(hint))
            {
                _hint.SetOrHide(hint);
            }
        }

        // The picture of what is missing, the list, and on a click how to go about it.
        private void ShowCard()
        {
            if (_button == null || _guide == null)
            {
                return;
            }
            _rows.Clear();
            Sprite picture = null;
            foreach (var need in _guide.Needs)
            {
                if (picture == null && need.Have < need.Need)
                {
                    picture = UiIcons.Find(_theme, need.ItemId);
                }
                if (_rows.Count < 3)
                {
                    _rows.Add(new ItemModel
                    {
                        Id = need.ItemId,
                        IconId = need.ItemId,
                        Title = Text.Name(need.ItemId),
                        Value = Text.Get("ui.have-need", need.Have, need.Need),
                        Mark = need.Have < need.Need ? ItemMark.Missing : ItemMark.Enough
                    });
                }
            }
            _picture.sprite = picture;
            _picture.gameObject.SetActive(picture != null);
            _needs.gameObject.SetActive(_rows.Count > 0);
            _needs.Bind(_rows);
            _how.SetOrHide(_isOpen ? Text.Get(HowOf(_guide.Hint.RoomId)) : null);
        }

        private static string HowOf(string roomId)
        {
            return roomId switch
            {
                null => "ui.goal.how-none",
                StationRooms.Airlock => "ui.goal.how-airlock",
                StationRooms.CryoPods => "ui.goal.how-sleep",
                _ => "ui.goal.how-room"
            };
        }

        private void Toggle()
        {
            // Let go of it, or the next Space or Enter would press it again.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            _isOpen = !_isOpen;
            ShowCard();
        }

        private void HandleStory(StoryChangedEvent e)
        {
            _isDirty = true;
        }

        private void HandleStorage(StorageChangedEvent e)
        {
            _isDirty = true;
        }

        private void HandleLoot(LootCollectedEvent e)
        {
            _isDirty = true;
        }

        private void HandlePhase(DayPhaseChangedEvent e)
        {
            _isDirty = true;
        }

        private void HandleRoom(RoomRepairedEvent e)
        {
            _isDirty = true;
        }
    }
}
