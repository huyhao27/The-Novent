using System;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;

namespace Novent.UI.Flow
{
    /// <summary>
    /// What the player has to see next in the station: first the choice that blocks everything, then
    /// what just happened, then what people say about it, then the end of the chapter.
    /// </summary>
    public sealed class StationQueue
    {
        private readonly UiInbox _inbox;
        private readonly IExpedition _expedition;
        private readonly ITrade _trade;
        private readonly IStory _story;
        private readonly Func<INetSession> _session;
        private string _shownSceneId;
        private bool _hasShownChapterEnd;

        public StationQueue(UiInbox inbox, IExpedition expedition, ITrade trade, IStory story,
            Func<INetSession> session = null)
        {
            _inbox = inbox ?? throw new ArgumentNullException(nameof(inbox));
            _expedition = expedition ?? throw new ArgumentNullException(nameof(expedition));
            _trade = trade ?? throw new ArgumentNullException(nameof(trade));
            _story = story ?? throw new ArgumentNullException(nameof(story));
            _session = session ?? (() => null);
        }

        /// <summary>
        /// A guest's "I read it" takes a moment to come back from the host; without this the same
        /// screen would open again in between.
        /// </summary>
        public void MarkShown(StationScreen screen)
        {
            if (screen == StationScreen.Dialogue)
            {
                _shownSceneId = _story.PendingSceneId;
                _inbox.RestSceneId = _shownSceneId;
            }
            _hasShownChapterEnd |= screen == StationScreen.ChapterEnd;
        }

        public void SuspendDialogue()
        {
            _shownSceneId = null;
        }

        public void SuspendChapterEnd()
        {
            _hasShownChapterEnd = false;
        }

        public StationScreen Next()
        {
            _inbox.FollowDialogueSession(_story.DialogueSessionId);
            // Nothing comes up over someone still climbing out of the airlock.
            if (_trade.Session != null || TripCut.Playing != null)
            {
                return StationScreen.None;
            }
            var session = _session();
            var isCrew = !INetSession.IsAlone(session) || _expedition.IsCrewTrip;
            if (_expedition.Current != null || _expedition.IsWaitingForCrewReport)
            {
                return isCrew && session != null && _expedition.IsHome(session.LocalPlayer) && CanShowDialogue(isCrew)
                    ? StationScreen.Dialogue : StationScreen.None;
            }
            // Asked from the saved result, not the inbox: the choice must come back after loading a save.
            if (_expedition.LastResult is { IsAwaitingChoice: true })
            {
                return StationScreen.TripReport;
            }
            if (_inbox.HasTradeReport && _trade.LastReport != null)
            {
                return StationScreen.TradeReport;
            }
            if (_inbox.HasTripReport && _expedition.LastResult != null)
            {
                return StationScreen.TripReport;
            }
            if (CanShowDialogue(isCrew))
            {
                return StationScreen.Dialogue;
            }
            return !_hasShownChapterEnd && _story.PendingSceneId == null && _story.HasPendingChapterEnd
                ? StationScreen.ChapterEnd
                : StationScreen.None;
        }

        private bool CanShowDialogue(bool isCrew)
        {
            var scene = _story.PendingSceneId;
            return !string.IsNullOrEmpty(scene) && scene != _shownSceneId
                && (!isCrew || _inbox.RestSceneId == null || _inbox.RestSceneId == scene);
        }
    }
}
