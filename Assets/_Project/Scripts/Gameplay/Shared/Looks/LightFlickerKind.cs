namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>How the brightness of a lamp moves.</summary>
    public enum LightFlickerKind
    {
        Static = 0,
        Breathe = 1,
        Flicker = 2,
        Dying = 3,
        Pulse = 4,
        Screen = 5,

        /// <summary>A torn cable: dark, then a few flashes.</summary>
        Flash = 6,

        /// <summary>The same behind a layer of the background, twice as often at night.</summary>
        FarFlash = 7
    }
}
