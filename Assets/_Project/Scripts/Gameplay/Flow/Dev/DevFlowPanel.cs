using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;
using UnityEngine;

namespace Novent.Gameplay.Flow.Dev
{
    /// <summary>
    /// Test panel for Scenes/Dev/Flow_Test: start a session, then move between the gameplay scenes.
    /// Survives scene loads so the buttons stay on screen.
    /// </summary>
    public sealed class DevFlowPanel : MonoBehaviour
    {
        private ISceneFlow _flow;
        private ISessionLauncher _launcher;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            _flow = Services.Get<ISceneFlow>();
            _launcher = Services.Get<ISessionLauncher>();
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(Screen.width - 250, 10, 240, 260), GUI.skin.box);
            GUILayout.Label($"Scene: {_flow.Current?.ToString() ?? "(dev scene)"}");
            GUILayout.Label($"Session: {_launcher.Status.State} {_launcher.Status.Mode}");
            if (GUILayout.Button("Start offline"))
            {
                _launcher.StartOffline(new HostOptions(1));
            }
            if (GUILayout.Button("Host IP"))
            {
                _launcher.HostDirect(new HostOptions(1));
            }
            if (GUILayout.Button("Join 127.0.0.1"))
            {
                _launcher.JoinDirect("127.0.0.1");
            }
            foreach (var scene in new[] { GameScene.Station, GameScene.Expedition, GameScene.MainMenu })
            {
                if (GUILayout.Button($"Go to {scene}"))
                {
                    _flow.GoTo(scene);
                }
            }
            GUILayout.EndArea();
        }
    }
}
