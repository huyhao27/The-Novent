namespace Novent.Core.Session
{
    /// <summary>Where the launcher is in opening or closing a session.</summary>
    public enum SessionState
    {
        /// <summary>No session: the main menu.</summary>
        Idle = 0,
        Starting = 1,
        Running = 2,
        Stopping = 3,
        /// <summary>The last start or the running session failed; see SessionStatus.Error.</summary>
        Failed = 4
    }
}
