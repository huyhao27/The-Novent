using Novent.Gameplay.Shared.Stage;

namespace Novent.Gameplay.TripViews
{
    /// <summary>What all views need to know about the frame being drawn.</summary>
    public readonly struct TripFrame
    {
        public TripFrame(float time, float deltaTime, float alpha, ViewWindow window)
        {
            Time = time;
            DeltaTime = deltaTime;
            Alpha = alpha;
            Window = window;
        }

        public float Time { get; }

        public float DeltaTime { get; }

        /// <summary>0–1 between the last two simulation steps.</summary>
        public float Alpha { get; }

        public ViewWindow Window { get; }
    }
}
