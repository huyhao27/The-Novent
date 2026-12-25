using Novent.UI.Screens;

namespace Novent.UI.Menu
{
    public sealed class HowToPlayPresenter : ScreenPresenter
    {
        public HowToPlayPresenter(UiText text, IScreenHost host)
            : base(text, host)
        {
        }

        public override ScreenModel Build()
        {
            var model = new ScreenModel { Title = Text.Get("ui.menu.how"), Note = Text.Get("ui.menu.needs-keyboard") };
            KeyLines.Add(model.Lines, Text);
            return model;
        }
    }
}
