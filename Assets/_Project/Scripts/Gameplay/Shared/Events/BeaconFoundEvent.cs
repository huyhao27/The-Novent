namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A beacon became usable for recall. Published on every machine.</summary>
    public readonly struct BeaconFoundEvent
    {
        public BeaconFoundEvent(string beaconId)
        {
            BeaconId = beaconId;
        }

        public string BeaconId { get; }
    }
}
