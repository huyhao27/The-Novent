namespace Novent.Core.Session
{
    /// <summary>
    /// Why a session could not start or ended unexpectedly. The menu maps each value to text the
    /// player reads. Append only: values can end up in logs and bug reports.
    /// </summary>
    public enum SessionError
    {
        None = 0,
        /// <summary>The join code or address does not lead to an open room.</summary>
        RoomNotFound = 1,
        /// <summary>The address is malformed or the port cannot be used.</summary>
        InvalidAddress = 2,
        ConnectionFailed = 3,
        Timeout = 4,
        RoomFull = 5,
        /// <summary>Host and client run different game builds.</summary>
        VersionMismatch = 6,
        /// <summary>Sign-in or Relay could not be reached (no internet, service down).</summary>
        ServiceUnavailable = 7,
        /// <summary>The host closed the room or the connection dropped while running.</summary>
        Disconnected = 8
    }
}
