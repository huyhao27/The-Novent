namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A cryo pod reached the tow dock. Published on every machine.</summary>
    public readonly struct PodDeliveredEvent
    {
        public PodDeliveredEvent(string podId)
        {
            PodId = podId;
        }

        public string PodId { get; }
    }
}
