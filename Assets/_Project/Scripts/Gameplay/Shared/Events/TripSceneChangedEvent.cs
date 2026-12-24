namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The crew moved between the belt and Cinder. Published on every machine after everything is in place.</summary>
    public readonly struct TripSceneChangedEvent
    {
        public TripSceneChangedEvent(string fromSceneId, string toSceneId)
        {
            FromSceneId = fromSceneId;
            ToSceneId = toSceneId;
        }

        /// <summary>Null when the trip starts.</summary>
        public string FromSceneId { get; }

        public string ToSceneId { get; }
    }
}
