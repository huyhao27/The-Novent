namespace Novent.UI
{
    /// <summary>Where a panel is drawn and whether Back/Esc knows about it. Serialized: append only.</summary>
    public enum PanelLayer
    {
        /// <summary>On the stack; the newest one is on top and Back closes it.</summary>
        Screen = 0,

        /// <summary>Behind every screen, never on the stack.</summary>
        Hud = 1,

        /// <summary>In front of every screen, never on the stack (toasts, day card).</summary>
        Overlay = 2
    }
}
