using Unity.Netcode;

namespace Novent.Net.DayCycle
{
    /// <summary>The whole day state in one synced value, so clients never see half an update.</summary>
    public struct DayStateData : INetworkSerializeByMemcpy
    {
        public int Day;
        public int Phase;
        public int TripsTaken;
        public bool IsTripActive;
    }
}
