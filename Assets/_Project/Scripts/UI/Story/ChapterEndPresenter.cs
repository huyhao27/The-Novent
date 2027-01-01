using System;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Story;
using Novent.UI.Screens;

namespace Novent.UI.Story
{
    public sealed class ChapterEndPresenter : ScreenPresenter
    {
        private readonly IRequestChannel _requests;
        private readonly ISceneFlow _flow;
        private readonly Func<ChapterStats> _stats;
        private readonly IStory _story;

        public ChapterEndPresenter(
            UiText text, IScreenHost host, IRequestChannel requests, ISceneFlow flow, Func<ChapterStats> stats, IStory story)
            : base(text, host)
        {
            _requests = requests;
            _flow = flow;
            _stats = stats;
            _story = story;
        }

        public override ScreenModel Build()
        {
            var stats = _stats();
            var model = new ScreenModel
            {
                Title = Text.Get("ui.chapter.title"),
                PictureId = "ILL_ChapterEnd",
                DetailBody = Text.Get("ui.chapter.body"),
                Note = Text.Get("ui.chapter.thanks"),
                Primary = new ActionModel { Text = Text.Get("ui.chapter.keep-playing"), Pressed = Finish },
                Secondary = new ActionModel
                {
                    Text = Text.Get("ui.pause.to-menu"),
                    Pressed = () =>
                    {
                        Finish();
                        _flow.GoTo(GameScene.MainMenu);
                    }
                }
            };
            // No trip report exists after a night's sleep, so the trip count can be unknown.
            if (stats.Trips > 0)
            {
                Add(model, "trips", stats.Trips);
            }
            Add(model, "days", stats.Days);
            Add(model, "trades", stats.Trades);
            Add(model, "rank", stats.PortRank);
            return model;
        }

        /// <summary>Back means the same as "keep playing": the screen counts as read either way.</summary>
        public override bool Back()
        {
            Finish();
            return true;
        }

        private void Finish()
        {
            _story.RememberChapterEndFinished();
            _requests.Send(new FinishChapterRequest());
            Host.Close();
        }

        private void Add(ScreenModel model, string id, int value)
        {
            model.Lines.Add(new ItemModel { Id = id, Title = Text.Get("ui.chapter." + id), Value = value.ToString() });
        }
    }
}
