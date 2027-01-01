using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Worlds;
using UnityEngine;

namespace Novent.Gameplay.Shared.StationViews
{
    /// <summary>A throwaway solo world for pressing Play in a scene that normally comes after the menu.</summary>
    public static class DevWorld
    {
        /// <param name="isFresh">Starts over instead of continuing the world of the last Play.</param>
        /// <returns>False when a world is already open or this is not the Editor: the scene was reached by playing.</returns>
        public static bool TryStart(string name, bool isFresh)
        {
            if (!Application.isEditor || !Services.TryGet(out IWorldLibrary worlds) || worlds.Current != null
                // A guest has no world of its own; the room it came into is the host's.
                || Services.Get<ISessionLauncher>().Status.State is SessionState.Starting or SessionState.Running)
            {
                return false;
            }
            if (isFresh)
            {
                worlds.Delete(name);
            }
            if (!worlds.TryOpen(name, out var world) && !worlds.TryCreate(name, null, out world))
            {
                Debug.LogError($"The dev world '{name}' could not be opened or created.");
                return false;
            }
            Services.Get<ISessionLauncher>().StartOffline(new HostOptions(world.Seed, 1));
            return true;
        }
    }
}
