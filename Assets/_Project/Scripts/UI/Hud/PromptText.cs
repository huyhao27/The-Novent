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
            return IncludesKey(option) ? text.Get(key, text.Get("ui.key." + option.Button)) : text.Get(key);
        }

        public static bool IncludesKey(in InteractionOption option) =>
            option.Label.IsEmpty && option.Kind is InteractionKinds.Return or InteractionKinds.Recall
                or InteractionKinds.Container or InteractionKinds.Loose or InteractionKinds.Drop
                or InteractionKinds.HandCapture or InteractionKinds.Bottle or InteractionKinds.Cache or InteractionKinds.ShareOxygen;
    }
}
