namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A foot of the local player touched the floor of the station or the port. Published on this machine only.</summary>
    public readonly struct FootstepEvent
    {
        public FootstepEvent(bool isRunning)
        {
            IsRunning = isRunning;
        }

        public bool IsRunning { get; }
    }
}
