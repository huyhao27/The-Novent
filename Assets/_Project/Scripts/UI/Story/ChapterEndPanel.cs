using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.UI.Screens;

namespace Novent.UI.Story
{
    public sealed class ChapterEndPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new ChapterEndPresenter(
                text, this, Services.Get<IRequestChannel>(), Services.Get<ISceneFlow>(), ReadStats, Services.Get<IStory>());
        }

        private static ChapterStats ReadStats()
        {
            var trade = Services.Get<ITrade>();
            return new ChapterStats(
                Services.Get<IDayCycle>().Day,
                Services.Get<IExpedition>().LastResult?.TripIndex ?? 0,
                trade.SessionsPlayed,
                trade.HighestRank);
        }
    }
}
