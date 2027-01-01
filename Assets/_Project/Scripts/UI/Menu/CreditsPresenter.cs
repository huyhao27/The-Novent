using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    public sealed class CreditsPresenter : ScreenPresenter
    {
        public CreditsPresenter(UiText text, IScreenHost host)
            : base(text, host)
        {
        }

        public override ScreenModel Build()
        {
            return new ScreenModel
            {
                Title = Text.Get("ui.menu.credits"),
                DetailBody = string.Join("\n\n",
                    Text.Get("ui.credits.music") + "\n" + Text.Get("ui.credits.music-license"),
                    Text.Get("ui.credits.effects"),
                    Text.Get("ui.credits.voice"),
                    Text.Get("ui.credits.fonts")),
                Note = Text.Get("ui.credits.notices"),
                Primary = new ActionModel { Text = Text.Get("ui.credits.back"), Pressed = Host.Close }
            };
        }
    }
}
