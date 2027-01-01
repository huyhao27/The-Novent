using Novent.Gameplay.Shared.Interaction;

namespace Novent.Gameplay.Input
{
    /// <summary>What pressing instead of holding has to know about the game in one step.</summary>
    public readonly struct HoldFacts
    {
        public HoldFacts(bool isTapToHold, InteractionButton? running, bool doesToolHold, bool isToolWorking, bool isSharing = false)
        {
            IsTapToHold = isTapToHold;
            Running = running;
            DoesToolHold = doesToolHold;
            IsToolWorking = isToolWorking;
            IsSharing = isSharing;
        }

        public bool IsTapToHold { get; }

        /// <summary>Button of the interaction in progress.</summary>
        public InteractionButton? Running { get; }

        /// <summary>The tool in hand works while the trigger is held. Guns fire once per click instead.</summary>
        public bool DoesToolHold { get; }

        public bool IsToolWorking { get; }

        public bool IsSharing { get; }
    }
}
