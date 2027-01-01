using Novent.Gameplay.Shared.Interaction;
using Novent.UI.Screens;

namespace Novent.UI.Hud
{
    /// <summary>The words of a prompt: its own label, the feature's text, or the UI's plain fallback.</summary>
    public static class PromptText
    {
        public static string Of(UiText text, in InteractionOption option)
        {
            if (!option.Label.IsEmpty)
            {
                return text.Get(option.Label);
            }
            var key = "prompt." + option.Kind;
            key = text.Has(key) ? key : "ui.prompt." + option.Kind;
            return text.Get(key);
        }
    }
}
