using System;
using Novent.Core.Requests;
using Novent.Core.Scenes;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;
using UnityEngine;

namespace Novent.Gameplay.Flow
{
    /// <summary>
    /// Host-side scene changes through ChangeSceneRequest, plus the way back to the menu: leaving,
    /// or a session that drops, loads MainMenu on this machine only.
    /// </summary>
    public sealed class SceneFlow : ISceneFlow, IDisposable
    {
        private readonly IRequestChannel _requests;
        private readonly SceneLoader _loader;
        private readonly ISessionLauncher _launcher;
        private readonly Func<string> _activeSceneName;
        private readonly Func<INetSession> _session;

        public SceneFlow(
            IRequestChannel requests,
            SceneLoader loader,
            ISessionLauncher launcher,
            Func<string> activeSceneName,
            Func<INetSession> session)
        {
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
            _activeSceneName = activeSceneName ?? throw new ArgumentNullException(nameof(activeSceneName));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _requests.Register<ChangeSceneRequest>(HandleChangeScene);
            _launcher.StatusChanged += HandleSessionStatus;
        }

        public GameScene? Current => Enum.TryParse(_activeSceneName(), out GameScene scene) ? scene : null;

        public void GoTo(GameScene scene)
        {
            if (scene == GameScene.MainMenu)
            {
                // Each machine leaves on its own; the host leaving ends the session for everyone.
                _launcher.Leave();
                _loader.LoadLocal(GameScene.MainMenu.ToString());
                return;
            }
            _requests.Send(new ChangeSceneRequest { Scene = scene });
        }

        /// <summary>MainMenu → Station (after starting a session), Station ↔ Expedition, Station ↔ Port.</summary>
        public static bool IsAllowed(GameScene? from, GameScene to)
        {
            return to switch
            {
                GameScene.Station => from is GameScene.MainMenu or GameScene.Expedition or GameScene.Port or null,
                GameScene.Expedition => from is GameScene.Station or null,
                GameScene.Port => from is GameScene.Station or null,
                _ => false
            };
        }

        public void Dispose()
        {
            _requests.Unregister<ChangeSceneRequest>(HandleChangeScene);
            _launcher.StatusChanged -= HandleSessionStatus;
        }

        private void HandleChangeScene(PlayerId sender, ChangeSceneRequest request)
        {
            // Moving the whole group is the host's call (GDD: the host leads); a group vote comes
            // later with the Vote module and will send its result from the host.
            if (sender != _session().LocalPlayer)
            {
                Debug.LogWarning($"Scene change to {request.Scene} from {sender} refused: only the host moves the group.");
                return;
            }
            var current = Current;
            if (current == request.Scene)
            {
                return;
            }
            if (!IsAllowed(current, request.Scene))
            {
                Debug.LogWarning($"Scene change {current} → {request.Scene} from {sender} refused.");
                return;
            }
            _loader.Load(request.Scene.ToString());
        }

        private void HandleSessionStatus(SessionStatus status)
        {
            // A dropped session (host quit, network lost) must not leave the player in a dead world.
            if (status.State == SessionState.Failed && Current is GameScene.Station or GameScene.Expedition or GameScene.Port)
            {
                Debug.Log($"Session ended ({status.Error}); back to {GameScene.MainMenu}.");
                _loader.LoadLocal(GameScene.MainMenu.ToString());
            }
        }
    }
}
