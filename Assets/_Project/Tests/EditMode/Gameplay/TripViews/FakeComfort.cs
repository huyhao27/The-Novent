using Novent.Gameplay.Shared.Visuals;

namespace Novent.Tests.Gameplay.TripViews
{
    internal sealed class FakeComfort : IViewComfort
    {
        public bool IsMotionReduced { get; set; }

        public bool IsFlickerReduced { get; set; }

        public float Brightness { get; set; } = 1f;

        public float DustShare { get; set; } = 1f;

        public bool HasLights { get; set; } = true;
    }
}
