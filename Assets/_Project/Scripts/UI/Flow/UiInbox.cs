using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Flow;
using Novent.UI.Story;
using UnityEngine;

namespace Novent.UI.Flow
{
    /// <summary>
    /// Reports the player has not read yet. Lives for the whole run, because a trip ends in one Unity
    /// scene and its report is read in the next.
    /// </summary>
    public sealed class UiInbox : IDisposable
    {
        private readonly List<NoticePostedEvent> _notices = new();
        private int _noticeFrame = -1;
        private int _openedFrame = -1;
        private string _dialogueSessionId;

        public UiInbox()
        {
            EventBus<NoticePostedEvent>.Subscribe(HandleNotice);
            EventBus<TripStartedEvent>.Subscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Subscribe(HandleTripEnded);
            EventBus<TradeEndedEvent>.Subscribe(HandleTradeEnded);
            EventBus<DayStartedEvent>.Subscribe(HandleDayStarted);
            EventBus<DayPhaseChangedEvent>.Subscribe(HandlePhaseChanged);
            EventBus<WorldOpenedEvent>.Subscribe(HandleWorldOpened);
        }

        public bool HasTripReport { get; private set; }

        public bool HasTradeReport { get; private set; }

        /// <summary>Day to announce; 0 = nothing.</summary>
        public int NewDay { get; private set; }

        /// <summary>The place whose HUD was last on screen; null when a world has just been opened.</summary>
        public GameScene? LastPlace { get; private set; }

        public string RestSceneId { get; set; }

        public DialogueScript ActiveDialogue { get; set; }

        public void FollowDialogueSession(string id)
        {
            if (id != null && id != _dialogueSessionId)
            {
                _dialogueSessionId = id;
                RestSceneId = null;
                ActiveDialogue = null;
            }
        }

        public void MarkPlace(GameScene? place)
        {
            LastPlace = place;
        }

        public void MarkTripRead()
        {
            HasTripReport = false;
        }

        public void MarkTradeRead()
        {
            HasTradeReport = false;
        }

        public void MarkDayShown()
        {
            NewDay = 0;
        }

        /// <summary>Shows what a world had to say while it was opening, when the menu could not show it any more.</summary>
        public void RepeatOpeningNotices()
        {
            var isFromOpening = _openedFrame >= 0 && _openedFrame == _noticeFrame;
            var notices = _notices.ToArray();
            _openedFrame = -1;
            if (!isFromOpening)
            {
                return;
            }
            foreach (var notice in notices)
            {
                EventBus<NoticePostedEvent>.Publish(notice);
            }
        }

        public void Dispose()
        {
            EventBus<NoticePostedEvent>.Unsubscribe(HandleNotice);
            EventBus<TripStartedEvent>.Unsubscribe(HandleTripStarted);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTripEnded);
            EventBus<TradeEndedEvent>.Unsubscribe(HandleTradeEnded);
            EventBus<DayStartedEvent>.Unsubscribe(HandleDayStarted);
            EventBus<DayPhaseChangedEvent>.Unsubscribe(HandlePhaseChanged);
            EventBus<WorldOpenedEvent>.Unsubscribe(HandleWorldOpened);
        }

        private void HandleTripStarted(TripStartedEvent e)
        {
            HasTripReport = false;
            RestSceneId = null;
        }

        private void HandleTripEnded(TripEndedEvent e)
        {
            HasTripReport = true;
        }

        private void HandleTradeEnded(TradeEndedEvent e)
        {
            HasTradeReport = true;
            RestSceneId = null;
        }

        private void HandleDayStarted(DayStartedEvent e)
        {
            NewDay = e.Day;
            RestSceneId = null;
        }

        private void HandlePhaseChanged(DayPhaseChangedEvent e)
        {
            if (e.Phase == DayPhase.Sleep)
            {
                RestSceneId = null;
            }
        }

        private void HandleWorldOpened(WorldOpenedEvent e)
        {
            HasTripReport = false;
            HasTradeReport = false;
            NewDay = 0;
            LastPlace = null;
            RestSceneId = null;
            ActiveDialogue = null;
            // Notices of this frame, before or after this call, belong to the world: its scene is not there yet.
            _openedFrame = Time.frameCount;
        }

        private void HandleNotice(NoticePostedEvent e)
        {
            if (_noticeFrame != Time.frameCount)
            {
                if (_openedFrame >= 0 && _noticeFrame == _openedFrame)
                {
                    return;
                }
                _notices.Clear();
                _noticeFrame = Time.frameCount;
            }
            _notices.Add(e);
        }
    }
}
