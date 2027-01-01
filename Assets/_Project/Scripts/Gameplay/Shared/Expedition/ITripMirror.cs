namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>The running trip as the host tells it to the clients.</summary>
    public struct TripHeader
    {
        public bool IsRunning;
        public int TripIndex;
        public uint Seed;
        public int Phase;
        public string SceneId;
        public float Elapsed;
    }

    public interface ITripMirror
    {
        TripHeader ReadHeader();

        /// <summary>Client side: starts, moves or ends the local trip to match the host.</summary>
        void Follow(in TripHeader header);
    }
}
