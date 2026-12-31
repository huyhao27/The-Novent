namespace Novent.Core.Session
{
    /// <summary>Connection numbers for debug overlays. Implemented by the netcode launcher.</summary>
    public interface INetDiagnostics
    {
        /// <summary>Round trip to the host in milliseconds; 0 on the host or with no session.</summary>
        float RoundTripMs { get; }
    }
}
