using System;

namespace Novent.Core.Session
{
    /// <summary>
    /// The command line switches that let two games on one machine play together. Only the Editor
    /// and development builds read them.
    /// </summary>
    public sealed class DevArgs
    {
        private const string Prefix = "-novent-";

        public string JoinAddress { get; private set; }
        public ushort JoinPort { get; private set; } = ISessionLauncher.DefaultPort;
        public string Profile { get; private set; }
        public string SavesFolder { get; private set; }

        /// <summary>Name of a new world to open to the LAN at once; the name must be free.</summary>
        public string HostWorld { get; private set; }

        /// <summary>A text file the game polls for what to do next, see DevDrive.</summary>
        public string DriveFile { get; private set; }

        /// <summary>True when any switch was given.</summary>
        public bool IsAny { get; private set; }

        public static DevArgs Parse(string[] args)
        {
            var result = new DevArgs();
            for (var i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith(Prefix, StringComparison.Ordinal) || !IsValue(args, i + 1))
                {
                    continue;
                }
                switch (args[i].Substring(Prefix.Length))
                {
                    case "join":
                        result.JoinAddress = args[++i];
                        if (IsValue(args, i + 1) && ushort.TryParse(args[i + 1], out var port))
                        {
                            result.JoinPort = port;
                            i++;
                        }
                        break;
                    case "host":
                        result.HostWorld = args[++i];
                        break;
                    case "drive":
                        result.DriveFile = args[++i];
                        break;
                    case "profile":
                        result.Profile = args[++i];
                        break;
                    case "saves":
                        result.SavesFolder = args[++i];
                        break;
                    default:
                        continue;
                }
                result.IsAny = true;
            }
            return result;
        }

        private static bool IsValue(string[] args, int index)
        {
            return index < args.Length && !args[index].StartsWith("-", StringComparison.Ordinal);
        }
    }
}
