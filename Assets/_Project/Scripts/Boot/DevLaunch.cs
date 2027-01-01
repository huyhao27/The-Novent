using Novent.Core;
using Novent.Core.Session;
using Novent.Net.Dev;
using UnityEngine;

namespace Novent.Boot
{
    /// <summary>Acts on DevArgs once the first scene is up: joins a LAN room and logs positions.</summary>
    internal static class DevLaunch
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Run()
        {
            var args = GameBootstrap.Args;
            if (!args.IsAny)
            {
                return;
            }
            // Two windows on one machine: the one without focus must keep playing.
            Application.runInBackground = true;
            var log = new GameObject("[DevPositionLog]");
            Object.DontDestroyOnLoad(log);
            log.AddComponent<DevPositionLog>();
            if (args.JoinAddress != null)
            {
                Services.Get<ISessionLauncher>().JoinDirect(args.JoinAddress, args.JoinPort);
            }
        }
    }
}
