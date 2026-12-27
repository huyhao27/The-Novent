using Novent.Core.Events;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Events;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI
{
    /// <summary>The one place the UI speaks to the sound from: every button and panel goes through here.</summary>
    public static class UiSounds
    {
        public static void Cue(UiCue cue)
        {
            EventBus<UiCueEvent>.Publish(new UiCueEvent(cue));
        }

        /// <summary>Lets every button of a new panel or list item be heard.</summary>
        public static void Attach(GameObject root)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                Of(button);
            }
        }

        /// <summary>A button that goes back, closes or skips.</summary>
        public static void MarkBack(Button button)
        {
            Of(button).IsBack = true;
        }

        /// <summary>The button is locked only because Tally is short, which has its own sound.</summary>
        public static void MarkShortOfTally(Button button, bool isShort)
        {
            Of(button).IsShortOfTally = isShort;
        }

        private static ButtonSound Of(Button button)
        {
            return button.TryGetComponent<ButtonSound>(out var sound) ? sound : button.gameObject.AddComponent<ButtonSound>();
        }
    }
}
