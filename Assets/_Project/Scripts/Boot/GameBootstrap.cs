using System;
using Novent.Core;
using Novent.Core.Pooling;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Novent.Boot
{
    /// <summary>
    /// Composition root: the only place shared services are created. Runs before the first scene
    /// of every Play, so any scene can be played directly. Add a new service here, in dependency order.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            var root = new GameObject("[Services]");
            Object.DontDestroyOnLoad(root);

            Services.Register(new SaveService(new FileSaveStore()));
            Services.Register(new PoolService(root.transform));
            // Placeholder until a world is created or loaded: the world flow then re-registers the
            // session with the seed stored in that world's save (or the netcode session when hosting
            // or joining), so the same world always regenerates the same map and loot.
            Services.Register<INetSession>(new OfflineSession(Environment.TickCount));
            // Solo is host with no clients, so requests are handled locally until Novent.Net swaps in its channel.
            Services.Register<IRequestChannel>(new LocalRequestChannel(Services.Get<INetSession>()));
            // Fake until Novent.Net implements ISessionLauncher; the delay lets menus show their connecting state.
            Services.Register<ISessionLauncher>(new FakeSessionLauncher(0.5f));

            Services.MarkReady();
        }
    }
}
