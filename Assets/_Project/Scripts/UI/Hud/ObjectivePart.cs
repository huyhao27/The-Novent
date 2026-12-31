using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Story;
using Novent.UI.Theme;
using UnityEngine;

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

        private IStory _story;
        private IStationGuide _guide;
        private Shown<string> _shownObjective;
        private Shown<string> _shownHint;
        private bool _isDirty;
        private float _left;

        protected override void OnBegin()
        {
            _story = Services.Get<IStory>();
            Services.TryGet(out _guide);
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

        public override void Refresh(float deltaTime)
        {
            if (_isDirty)
            {
                _isDirty = false;
                Rewrite();
            }
            _left -= deltaTime;
            SetActive(_card, _staysOpen || _left > 0f);
        }

        private void Rewrite()
        {
            var objective = _story.Objective.IsEmpty ? null : Text.Get("ui.hud.goal", _story.Objective);
            if (_shownObjective.Changes(objective))
            {
                _objective.Set(objective);
                _left = Settings.ObjectiveSeconds;
            }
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
