using Novent.Gameplay.Shared.Audio;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The UI of this machine did something that is heard.</summary>
    public readonly struct UiCueEvent
    {
        public UiCueEvent(UiCue cue)
        {
            Cue = cue;
        }

        public UiCue Cue { get; }
    }
}
