using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Novent.Net
{
    /// <summary>IPv4 addresses for Direct mode: what to show the host, what a joiner typed.</summary>
    public static class LocalAddress
    {
        public static string FindLanIPv4()
        {
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up
                    || adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }
                foreach (var unicast in adapter.GetIPProperties().UnicastAddresses)
                {
                    if (unicast.Address.AddressFamily == AddressFamily.InterNetwork)
                    {
                        return unicast.Address.ToString();
                    }
                }
            }
            return "127.0.0.1";
        }

        /// <summary>A dotted IPv4 address or "localhost"; null for anything else (hostnames, IPv6, "1").</summary>
        public static string NormalizeJoinAddress(string address)
        {
            var trimmed = address?.Trim();
            if (string.Equals(trimmed, "localhost", StringComparison.OrdinalIgnoreCase))
            {
                return "127.0.0.1";
            }
            // IPAddress.TryParse accepts "1" as 0.0.0.1, which no player means.
            return IPAddress.TryParse(trimmed ?? string.Empty, out var parsed)
                && parsed.AddressFamily == AddressFamily.InterNetwork
                && trimmed.Split('.').Length == 4
                ? trimmed
                : null;
        }
    }
}
