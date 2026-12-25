using Novent.Gameplay.Shared.Visuals;

namespace Novent.Tests.Gameplay.StationViews
{
    /// <summary>A player with reduced motion, everything else as usual.</summary>
    internal sealed class FakeCalm : IViewComfort
    {
        public bool IsMotionReduced => true;

        public bool IsFlickerReduced => false;

        public float Brightness => 1f;

        public float DustShare => 1f;

        public bool HasLights => true;
    }
}
