namespace Novent.Core.Session
{
    /// <summary>Snapshot of the launcher, published whenever any field changes.</summary>
    public readonly struct SessionStatus
    {
        public static readonly SessionStatus Idle =
            new(SessionState.Idle, SessionMode.None, false, null, 0, null, SessionError.None);

        public SessionStatus(
            SessionState state,
            SessionMode mode,
            bool isHost,
            string address,
            ushort port,
            string joinCode,
            SessionError error)
        {
            State = state;
            Mode = mode;
            IsHost = isHost;
            Address = address;
            Port = port;
            JoinCode = joinCode;
            Error = error;
        }

        public SessionState State { get; }

        public SessionMode Mode { get; }

        /// <summary>True when this machine opened the room (also true for Offline).</summary>
        public bool IsHost { get; }

        /// <summary>
        /// Direct mode: the address clients connect to (host: an address of this machine friends can type;
        /// client: the address joined). Null otherwise.
        /// </summary>
        public string Address { get; }

        /// <summary>Direct mode: the port hosted on or joined. 0 otherwise.</summary>
        public ushort Port { get; }

        /// <summary>Relay mode: the code the host shares so friends can join. Null until the room is open.</summary>
        public string JoinCode { get; }

        public SessionError Error { get; }

        public override string ToString()
        {
            return $"{State} {Mode} host={IsHost} address={Address}:{Port} code={JoinCode} error={Error}";
        }
    }
}
