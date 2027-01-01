using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>The running trip as the host tells it to the clients.</summary>
    public struct TripHeader
    {
        public bool IsRunning;
        public bool IsCrewTrip;
        public ulong SoloPilot;
        public ulong[] SuffocatedPlayers;
        public int TripIndex;
        public uint Seed;
        public int Phase;
        public int DepartureCrewCount;
        public string SceneId;
        public float Elapsed;
        /// <summary>The host's map is still the first-trip one, fully stocked.</summary>
        public bool IsFirstMap;
        /// <summary>The trip that last ended with a report, 0 for none, and how it ended.</summary>
        public int EndedTripIndex;
        public int Outcome;
    }

    public interface ITripMirror
    {
        TripHeader ReadHeader();

        /// <summary>The parts of the running trip to keep in step, in trip order.</summary>
        IReadOnlyList<ITripSynced> Synced { get; }

        /// <summary>Client side: starts, moves or ends the local trip to match the host.</summary>
        void Follow(in TripHeader header);
    }
}
