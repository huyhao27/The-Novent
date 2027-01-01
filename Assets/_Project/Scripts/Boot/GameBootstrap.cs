using System;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Pooling;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Scenes;
using Novent.Core.Session;
using Novent.Net;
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
        internal static DevArgs Args { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            var root = new GameObject("[Services]");
            Object.DontDestroyOnLoad(root);

            Args = DevArgs.Parse(Debug.isDebugBuild ? Environment.GetCommandLineArgs() : Array.Empty<string>());
            var saveStore = Args.SavesFolder == null ? new FileSaveStore() : new FileSaveStore(Args.SavesFolder);
            Services.Register<ISaveStore>(saveStore);
            Services.Register(new SaveService(saveStore));
            Services.Register(new LocalSaves(saveStore));
            Services.Register(new PoolService(root.transform));
            Services.Register(new SceneLoader());
            // Placeholder until a world is created or loaded: the world flow then re-registers the
            // session with the seed stored in that world's save (or the netcode session when hosting
            // or joining), so the same world always regenerates the same map and loot.
            Services.Register<INetSession>(new OfflineSession(Environment.TickCount));
            // Lives for the whole run so module handlers survive session changes; Novent.Net plugs a
            // forwarder into it while this machine is a client.
            var requests = new RequestChannel(() => Services.Get<INetSession>().LocalPlayer);
            Services.Register(requests);
            Services.Register<IRequestChannel>(requests);
            var launcher = new NgoSessionLauncher(Resources.Load<NetConfig>(NetConfig.ResourcesPath)) { ProfileName = Args.Profile };
            Services.Register<ISessionLauncher>(launcher);
            Services.Register<INetDiagnostics>(launcher);

            InstallModules();

            Services.MarkReady();
        }

        // Modules come after the core services they may require; Services.Reset disposes the
        // installer, which uninstalls them.
        private static void InstallModules()
        {
            var installer = new ModuleInstaller();
            Services.Register(installer);

            var catalog = Resources.Load<ModuleCatalog>(ModuleCatalog.ResourcesPath);
            if (catalog == null)
            {
                Debug.LogWarning($"No ModuleCatalog at Resources/{ModuleCatalog.ResourcesPath}; no gameplay module installed.");
                return;
            }
#if UNITY_EDITOR
            catalog.SyncWithCode();
#endif
            try
            {
                installer.Install(catalog.EnabledModules());
            }
            catch (InvalidOperationException exception)
            {
                // Log instead of aborting: the core services above must stay usable so the scene still plays.
                Debug.LogException(exception);
            }
        }
    }
}
