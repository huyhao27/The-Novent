using System;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Common;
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
        private string _shownSceneId;
        private bool _hasShownChapterEnd;

        public StationQueue(UiInbox inbox, IExpedition expedition, ITrade trade, IStory story)
        {
            _inbox = inbox ?? throw new ArgumentNullException(nameof(inbox));
            _expedition = expedition ?? throw new ArgumentNullException(nameof(expedition));
            _trade = trade ?? throw new ArgumentNullException(nameof(trade));
            _story = story ?? throw new ArgumentNullException(nameof(story));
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
            }
            _hasShownChapterEnd |= screen == StationScreen.ChapterEnd;
        }

        public StationScreen Next()
        {
            // Nothing comes up over someone still climbing out of the airlock.
            if (_expedition.Current != null || _expedition.IsWaitingForCrewReport
                || _trade.Session != null || TripCut.Playing != null)
            {
                return StationScreen.None;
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
            if (!string.IsNullOrEmpty(_story.PendingSceneId) && _story.PendingSceneId != _shownSceneId)
            {
                return StationScreen.Dialogue;
            }
            return !_hasShownChapterEnd && _story.HasReached(GameIds.MilestoneChapterEnd) && !_story.HasFlag(StoryFlags.ChapterEndSeen)
                ? StationScreen.ChapterEnd
                : StationScreen.None;
        }
    }
}
