namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>
    /// What this machine's player asked of the picture. Views look it up through Services and use
    /// ViewComfort.Default when nothing is registered.
    /// </summary>
    public interface IViewComfort
    {
        /// <summary>No shake, sway or drift; changes happen at once.</summary>
        bool IsMotionReduced { get; }

        /// <summary>Blinking lights and flashes become steady.</summary>
        bool IsFlickerReduced { get; }

        /// <summary>Scene brightness; 1 = as drawn.</summary>
        float Brightness { get; }

        /// <summary>Amount of dust and debris effects; 1 = as designed.</summary>
        float DustShare { get; }

        /// <summary>Whether lights, glows and shadows are drawn.</summary>
        bool HasLights { get; }
    }
}
