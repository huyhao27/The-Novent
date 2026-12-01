using System;

namespace Novent.Core.Session
{
    /// <summary>
    /// Opens and closes play sessions for the menu. Calls return immediately; progress and failures
    /// arrive through StatusChanged, so the menu only binds to Status. When a session is Running,
    /// Services.Get&lt;INetSession&gt;() describes it. Get it with Services.Get&lt;ISessionLauncher&gt;().
    /// </summary>
    public interface ISessionLauncher
    {
        /// <summary>Default port for Direct mode when the player leaves it empty.</summary>
        public const ushort DefaultPort = 7777;

        SessionStatus Status { get; }

        /// <summary>Raised on the main thread after every Status change.</summary>
        event Action<SessionStatus> StatusChanged;

        /// <summary>Solo play: hosts locally and refuses every join.</summary>
        void StartOffline(HostOptions options);

        /// <summary>Hosts on this machine's IP; friends join with JoinDirect.</summary>
        void HostDirect(HostOptions options, ushort port = DefaultPort);

        void JoinDirect(string address, ushort port = DefaultPort);

        /// <summary>Hosts through Relay; Status.JoinCode is filled once the room is open.</summary>
        void HostRelay(HostOptions options);

        void JoinRelay(string joinCode);

        /// <summary>Leaves (or, as host, closes) the current session and returns to Idle. Safe to call when Idle.</summary>
        void Leave();
    }
}
