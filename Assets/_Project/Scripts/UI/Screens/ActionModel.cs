using System;

namespace Novent.UI.Screens
{
    /// <summary>A button with its reason when it cannot be pressed. A null model hides the button.</summary>
    public sealed class ActionModel
    {
        public string Text;
        public bool IsEnabled = true;

        /// <summary>Why it is disabled; shown next to the button.</summary>
        public string Reason;

        /// <summary>Disabled because there is not enough Tally.</summary>
        public bool IsShortOfTally;

        /// <summary>Loses something for good: drawn as the warning button.</summary>
        public bool IsDangerous;
        public Action Pressed;
        public Action PointerHeld;
        public Action PointerReleased;

        /// <summary>0-1, read every frame while the button shows; null = no bar on the button.</summary>
        public Func<float> Progress;
    }
}
