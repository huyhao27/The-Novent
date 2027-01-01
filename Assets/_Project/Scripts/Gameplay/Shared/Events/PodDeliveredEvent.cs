namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A cryo pod reached the tow dock. Published on every machine.</summary>
    public readonly struct PodDeliveredEvent
    {
        public PodDeliveredEvent(string podId, bool isCrewDelivery = false)
        {
            PodId = podId;
            IsCrewDelivery = isCrewDelivery;
        }

        public string PodId { get; }
        public bool IsCrewDelivery { get; }
    }
}
