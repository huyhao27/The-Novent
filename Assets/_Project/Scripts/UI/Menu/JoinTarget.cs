using System.Globalization;
using Novent.Core.Session;

namespace Novent.UI.Menu
{
    /// <summary>
    /// What the player typed to join a friend. One field takes both: anything with a dot or a colon
    /// (or "localhost") is an address, the rest is a room code.
    /// </summary>
    public readonly struct JoinTarget
    {
        private const string Localhost = "localhost";

        private JoinTarget(string code, string address, ushort port)
        {
            Code = code;
            Address = address;
            Port = port;
        }

        public string Code { get; }

        public string Address { get; }

        public ushort Port { get; }

        public bool IsAddress => Address != null;

        public static bool TryRead(string input, out JoinTarget target)
        {
            target = default;
            var text = input?.Trim();
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            var colon = text.IndexOf(':');
            var host = colon < 0 ? text : text.Substring(0, colon);
            if (colon < 0 && host.IndexOf('.') < 0 && host.ToLowerInvariant() != Localhost)
            {
                target = new JoinTarget(text.ToUpperInvariant(), null, 0);
                return true;
            }
            var port = ISessionLauncher.DefaultPort;
            if (colon >= 0 && !ushort.TryParse(text.Substring(colon + 1), NumberStyles.None, CultureInfo.InvariantCulture, out port))
            {
                return false;
            }
            target = new JoinTarget(null, host, port);
            return host.Length > 0;
        }
    }
}
