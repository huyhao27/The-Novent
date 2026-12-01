namespace Novent.Core.Session
{
    /// <summary>How the session was opened.</summary>
    public enum SessionMode
    {
        None = 0,
        /// <summary>Solo: this machine hosts and nobody else can join.</summary>
        Offline = 1,
        /// <summary>Host or join by IP address and port (LAN or port-forwarded).</summary>
        Direct = 2,
        /// <summary>Host or join through Unity Relay with a join code.</summary>
        Relay = 3
    }
}
